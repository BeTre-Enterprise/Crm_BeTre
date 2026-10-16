using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Modules.CommercialRecords;

public partial class IntegrationTests
{
    private static MultipartFormDataContent UploadForm(
        Guid entityId,
        string fileName,
        byte[] content,
        string declaredContentType = "application/octet-stream",
        string entityType = "Company")
    {
        var form = new MultipartFormDataContent();
        form.Add(new StringContent(entityType), "entityType");
        form.Add(new StringContent(entityId.ToString()), "entityId");
        form.Add(new ByteArrayContent(content)
        {
            Headers = { ContentType = MediaTypeHeaderValue.Parse(declaredContentType) }
        }, "file", fileName);

        return form;
    }

    private static byte[] PdfBytes(string tail = "conteudo") =>
        [.. new byte[] { 0x25, 0x50, 0x44, 0x46 }, .. Encoding.UTF8.GetBytes(tail)];

    [Fact]
    public async Task Upload_recusa_extensao_sem_uso_comercial()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));
        var companyId = await CreateCompanyAsync(client, "Anexo Extensao");

        using var form = UploadForm(companyId, "payload.svg", Encoding.UTF8.GetBytes("<svg onload=alert(1)>"));
        var response = await client.PostAsync("/api/v1/attachments/upload", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Upload_recusa_arquivo_renomeado()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));
        var companyId = await CreateCompanyAsync(client, "Anexo Renomeado");

        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00 };

        using var form = UploadForm(companyId, "disfarcado.pdf", png, "application/pdf");
        var response = await client.PostAsync("/api/v1/attachments/upload", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Upload_recusa_arquivo_vazio()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));
        var companyId = await CreateCompanyAsync(client, "Anexo Vazio");

        using var form = UploadForm(companyId, "vazio.pdf", []);
        var response = await client.PostAsync("/api/v1/attachments/upload", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Upload_nao_deixa_o_cliente_escolher_onde_o_arquivo_e_gravado()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));
        var companyId = await CreateCompanyAsync(client, "Anexo Travessia");

        using var form = UploadForm(companyId, "documento.pdf", PdfBytes(), "application/pdf", "../../../etc");
        var response = await client.PostAsync("/api/v1/attachments/upload", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Upload_guarda_nome_de_exibicao_sem_caminho()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));
        var companyId = await CreateCompanyAsync(client, "Anexo Nome");

        using var form = UploadForm(companyId, "../../segredo.pdf", PdfBytes(), "application/pdf");
        var response = await client.PostAsync("/api/v1/attachments/upload", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ReadJson(response);
        Assert.Equal("segredo.pdf", created.GetProperty("fileName").GetString());
    }

    [Fact]
    public async Task Metadata_nao_aceita_mais_chave_de_armazenamento_do_cliente()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));
        var companyId = await CreateCompanyAsync(client, "Anexo Chave");

        var response = await client.PostAsJsonAsync("/api/v1/attachments/metadata", new
        {
            entityType = "Company",
            entityId = companyId,
            fileName = "externo.pdf",
            contentType = "application/pdf",
            sizeBytes = 10,
            storageKey = "Company/deadbeef/arquivo-de-outra-pessoa.pdf",
            externalReference = "https://drive.example.com/x"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ReadJson(response);

        Assert.False(created.GetProperty("hasContent").GetBoolean());

        var download = await client.GetAsync($"/api/v1/attachments/{created.GetProperty("id").GetString()}/content");
        Assert.Equal(HttpStatusCode.NotFound, download.StatusCode);
    }

    [Fact]
    public async Task Download_nao_deixa_o_navegador_adivinhar_o_tipo_nem_abrir_na_origem()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));
        var companyId = await CreateCompanyAsync(client, "Anexo Download");

        using var form = UploadForm(companyId, "documento.pdf", PdfBytes(), "application/pdf");
        var uploaded = await ReadJson(await client.PostAsync("/api/v1/attachments/upload", form));

        var download = await client.GetAsync($"/api/v1/attachments/{uploaded.GetProperty("id").GetString()}/content");

        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("nosniff", download.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("application/pdf", download.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Download_de_anexo_inexistente_responde_404()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));

        var response = await client.GetAsync($"/api/v1/attachments/{Guid.NewGuid()}/content");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Download_sem_autenticacao_e_recusado()
    {
        var factory = CreateFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/attachments/{Guid.NewGuid()}/content");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Upload_e_download_ficam_registrados_no_audit_sem_o_conteudo()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));
        var companyId = await CreateCompanyAsync(client, "Anexo Auditado");

        var conteudo = "conteudo-que-nao-pode-ir-para-o-audit";
        using var form = UploadForm(companyId, "documento.pdf", PdfBytes(conteudo), "application/pdf");
        var uploaded = await ReadJson(await client.PostAsync("/api/v1/attachments/upload", form));

        await client.GetAsync($"/api/v1/attachments/{uploaded.GetProperty("id").GetString()}/content");

        var upload = await FindAuditEntryAsync(client, AuditActions.AttachmentUpload, companyId.ToString());
        var download = await FindAuditEntryAsync(client, AuditActions.AttachmentDownload, companyId.ToString());

        foreach (var entry in new[] { upload, download })
        {
            var metadata = entry.GetProperty("metadataJson").GetString() ?? string.Empty;
            Assert.DoesNotContain(conteudo, metadata, StringComparison.Ordinal);
            Assert.Contains("documento.pdf", metadata, StringComparison.Ordinal);
        }

        Assert.True(AuditActionPolicy.RecordsRequestOrigin(AuditActions.AttachmentDownload));
    }

    [Fact]
    public async Task Upload_guarda_checksum_do_conteudo()
    {

        var factory = CreateFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAndGetToken(client));
        var companyId = await CreateCompanyAsync(client, "Anexo Checksum");

        var bytes = PdfBytes("integridade");
        using var form = UploadForm(companyId, "documento.pdf", bytes, "application/pdf");
        var created = await ReadJson(await client.PostAsync("/api/v1/attachments/upload", form));

        Assert.Equal(AttachmentPolicy.Checksum(bytes), created.GetProperty("checksum").GetString());
    }

    [Fact]
    public async Task Politica_de_anexo_publicada_bate_com_a_politica_aplicada()
    {
        var client = await AdminClientAsync();

        var policy = await ReadJson(await client.GetAsync("/api/v1/attachments/policy"));

        Assert.Equal(AttachmentPolicy.MaxFileSizeBytes, policy.GetProperty("maxFileSizeBytes").GetInt64());

        var published = policy.GetProperty("allowedExtensions").EnumerateArray()
            .Select(x => x.GetString()!)
            .ToArray();

        Assert.NotEmpty(published);
        Assert.All(published, extension =>
            Assert.True(AttachmentPolicy.IsAllowedExtension($"arquivo{extension}"),
                $"A politica publica {extension}, mas o servidor recusa."));

        Assert.DoesNotContain(".svg", published);
        Assert.DoesNotContain(".html", published);
        Assert.DoesNotContain(".exe", published);
    }

}
