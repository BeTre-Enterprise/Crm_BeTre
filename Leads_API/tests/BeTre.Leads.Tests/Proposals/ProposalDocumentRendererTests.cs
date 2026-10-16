using System.Globalization;
using BeTre.Leads.Application.Modules.Proposals.Documents;
using BeTre.Leads.Application.Modules.Proposals.Dtos;
using BeTre.Leads.Application.Modules.Proposals.Interfaces;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Proposals;

namespace BeTre.Leads.Tests.Proposals;

public sealed class ProposalDocumentRendererTests
{
    private sealed class FakeBranding : IProposalBrandingAssets
    {
        public string GetHeaderLogoDataUri() => "data:image/png;base64,AAA";
        public string GetWatermarkLogoDataUri() => "data:image/png;base64,BBB";
    }

    private static readonly DateTime Emissao = new(2026, 5, 20, 13, 45, 0, DateTimeKind.Utc);

    private static ProposalItemDto Item(
        string title,
        decimal quantity = 1m,
        decimal unitPrice = 1000m,
        ProposalItemNature nature = ProposalItemNature.OneTime,
        OpportunityRevenueRecurrence? frequency = null,
        int? interval = null,
        bool indefinite = false,
        int? cycles = null,
        string? consideration = null,
        string? description = null) =>
        new(
            Guid.NewGuid(),
            null,
            null,
            title,
            description,
            nature == ProposalItemNature.NonFinancial ? 0m : quantity,
            nature == ProposalItemNature.NonFinancial ? 0m : unitPrice,
            nature == ProposalItemNature.NonFinancial ? 0m : quantity * unitPrice,
            nature.ToString(),
            null,
            frequency?.ToString(),
            interval,
            null,
            null,
            cycles,
            indefinite,
            consideration);

    private static ProposalDocumentSnapshot Snapshot(
        IReadOnlyCollection<ProposalItemDto>? items = null,
        string? companyName = "Cliente Exemplo Ltda",
        int version = 2,
        bool withValidity = true)
    {
        var proposal = new ProposalDetailsDto(
            Guid.NewGuid(),
            Guid.NewGuid(),
            version,
            ProposalStatus.Sent,
            withValidity ? new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc) : null,
            SentAt: Emissao,
            AcceptedAt: null,
            RejectedAt: null,
            RejectedReason: null,
            Notes: "Observações comerciais da rodada.",
            TotalCost: 1000m,
            Currency: "BRL",
            MarkupPercent: 20m,
            GrossPrice: 1200m,
            DiscountAmount: 0m,
            DiscountDescription: null,
            AdjustmentAmount: 0m,
            AdjustmentDescription: null,
            ShowItemUnitPrices: true,
            ShowItemTotals: true,
            ShowMarkup: false,
            ShowInternalCosts: false,
            ReturnedToDraftAt: null,
            ReturnToDraftReason: null,
            CancelledAt: null,
            CancelReason: null,
            IsDeleted: false,
            DeletedAt: null,
            DeleteReason: null,
            FinalPrice: 1200m,
            Total: 1200m,
            CreatedAt: Emissao,
            UpdatedAt: null,
            RowVersion: Array.Empty<byte>(),
            Items: items ?? [Item("Implantação")],
            Sections: []);

        return new ProposalDocumentSnapshot(
            proposal,
            new ProposalDocumentParty(companyName, "Fulano de Tal", "Projeto de expansão"),
            Emissao);
    }

    private sealed class NoBrowser : IPdfBrowserLocator
    {
        public string? ResolveExecutable() => null;
    }

    private static string Render(ProposalDocumentSnapshot snapshot) =>
        System.Net.WebUtility.HtmlDecode(
            new ProposalDocumentRenderer(new FakeBranding(), new NoBrowser()).RenderHtml(snapshot));

    [Fact]
    public void O_mesmo_snapshot_desenha_o_mesmo_documento()
    {

        var snapshot = Snapshot();

        Assert.Equal(Render(snapshot), Render(snapshot));
    }

    [Fact]
    public void A_capa_diz_para_quem_qual_versao_e_ate_quando()
    {

        var html = Render(Snapshot());

        Assert.Contains("Cliente Exemplo Ltda", html);
        Assert.Contains("Fulano de Tal", html);
        Assert.Contains("Projeto de expansão", html);
        Assert.Contains("v2", html);
        Assert.Contains("20/05/2026", html);
        Assert.Contains("30/06/2026", html);
    }

    [Fact]
    public void Proposta_sem_validade_diz_isso_em_vez_de_um_traco()
    {

        var html = Render(Snapshot(withValidity: false));

        Assert.Contains("sem data de validade", html);
    }

    [Fact]
    public void Item_recorrente_mostra_a_periodicidade_e_nao_so_o_valor()
    {

        var html = Render(Snapshot([
            Item("Sustentação", unitPrice: 4000m, nature: ProposalItemNature.Recurring,
                frequency: OpportunityRevenueRecurrence.Monthly, interval: 1, indefinite: true)
        ]));

        Assert.Contains("Mensal", html);
        Assert.Contains("prazo indeterminado", html);
        Assert.Contains("um ciclo", html);
    }

    [Fact]
    public void Recorrencia_com_intervalo_maior_que_um_e_escrita_por_extenso()
    {
        var html = Render(Snapshot([
            Item("Revisão", nature: ProposalItemNature.Recurring,
                frequency: OpportunityRevenueRecurrence.Monthly, interval: 3, cycles: 4)
        ]));

        Assert.Contains("a cada 3 meses", html);
        Assert.Contains("4 ciclo(s)", html);
    }

    [Fact]
    public void Item_sem_cobranca_nao_e_impresso_como_zero()
    {

        var html = Render(Snapshot([
            Item("Piloto assistido", nature: ProposalItemNature.NonFinancial, consideration: "Case")
        ]));

        Assert.Contains("Sem cobrança", html);
        Assert.Contains("Contrapartida: case de sucesso", html);
        Assert.Contains("não entram nos totais", html);

        var escopo = html[html.IndexOf("Escopo do Projeto", StringComparison.Ordinal)
            ..html.IndexOf("Investimento e Condições", StringComparison.Ordinal)];
        Assert.DoesNotContain("R$", escopo);
    }

    [Fact]
    public void A_ordem_dos_itens_e_a_que_veio_e_nao_e_reordenada()
    {

        var html = Render(Snapshot([
            Item("Terceiro"),
            Item("Primeiro"),
            Item("Segundo")
        ]));

        var terceiro = html.IndexOf("Terceiro", StringComparison.Ordinal);
        var primeiro = html.IndexOf("Primeiro", StringComparison.Ordinal);
        var segundo = html.IndexOf("Segundo", StringComparison.Ordinal);

        Assert.True(terceiro < primeiro && primeiro < segundo);
    }

    [Fact]
    public void Proposta_sem_itens_nao_imprime_a_expressao_do_colspan()
    {

        var html = Render(Snapshot([]));

        Assert.DoesNotContain("ShowItemUnitPrices", html);
        Assert.Contains("""colspan="5" """.TrimEnd(), html);
        Assert.Contains("Nenhum item comercial", html);
    }

    [Fact]
    public void O_documento_nao_afirma_refletir_o_estado_atual_do_CRM()
    {

        var html = Render(Snapshot());

        Assert.DoesNotContain("vigentes no CRM no momento", html);
        Assert.DoesNotContain("Status atual da proposta", html);
        Assert.Contains("congelados na emissão", html);
    }

    [Fact]
    public void O_nome_do_arquivo_carrega_versao_origem_e_instante()
    {
        var renderer = new ProposalDocumentRenderer(new FakeBranding(), new NoBrowser());

        var name = renderer.FileName(3, "email", Emissao);

        Assert.Equal("proposta-comercial-v3-email-20260520134500.pdf", name);
    }

    [Fact]
    public void Cliente_desconhecido_nao_quebra_o_documento()
    {

        var html = Render(Snapshot(companyName: null));

        Assert.Contains("PROPOSTA COMERCIAL", html);
        Assert.Contains("Cliente", html);
    }

    [Fact]
    public void Valores_saem_na_cultura_do_documento_independente_da_maquina()
    {

        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            var html = Render(Snapshot());

            Assert.Contains("1.200,00", html);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
