using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using BeTre.Leads.Application.Modules.Proposals.Interfaces;
using BeTre.Leads.Application.Modules.Proposals.Dtos;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Proposals;

namespace BeTre.Leads.Application.Modules.Proposals.Documents;

public sealed class ProposalDocumentRenderer : IProposalDocumentRenderer
{
    private static readonly CultureInfo DocumentCulture = CultureInfo.GetCultureInfo("pt-BR");

    private readonly IProposalBrandingAssets _branding;
    private readonly IPdfBrowserLocator _browser;

    public ProposalDocumentRenderer(IProposalBrandingAssets branding, IPdfBrowserLocator browser)
    {
        _branding = branding ?? throw new ArgumentNullException(nameof(branding));
        _browser = browser ?? throw new ArgumentNullException(nameof(browser));
    }

    public string RenderHtml(ProposalDocumentSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        return BuildProposalDocumentHtml(
            snapshot,
            ResolveCurrency(snapshot.Proposal),
            DocumentCulture,
            _branding.GetHeaderLogoDataUri(),
            _branding.GetWatermarkLogoDataUri());
    }

    public byte[] RenderPdf(ProposalDocumentSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        return BuildProposalPdfBytes(
            RenderHtml(snapshot),
            snapshot.Proposal,
            ResolveCurrency(snapshot.Proposal),
            DocumentCulture);
    }

    public string RenderEmailBody(ProposalDocumentSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return BuildProposalEmailHtml(snapshot.Proposal, DocumentCulture);
    }

    public string FileName(int version, string source, DateTime generatedAt) =>
        $"proposta-comercial-v{version}-{source}-{generatedAt:yyyyMMddHHmmss}.pdf";

    private static string ResolveCurrency(ProposalDetailsDto proposal) =>
        string.IsNullOrWhiteSpace(proposal.Currency) ? "BRL" : proposal.Currency;

    private static string Encode(string? value) =>
        string.IsNullOrEmpty(value) ? string.Empty : WebUtility.HtmlEncode(value);

    private static string BuildProposalDocumentHtml(
        ProposalDocumentSnapshot snapshot,
        string currency,
        CultureInfo culture,
        string headerLogoUrl,
        string watermarkLogoUrl)
    {
        var proposal = snapshot.Proposal;
        var html = new StringBuilder();
        var activeSections = proposal.Sections
            .Where(section => section.IsActive)
            .OrderBy(section => section.SortOrder)
            .ToList();
        AppendDocumentStart(html);
        AppendCoverPage(html, snapshot, currency, culture, headerLogoUrl, watermarkLogoUrl, activeSections);
        AppendContextPage(html, snapshot, currency, culture, headerLogoUrl, watermarkLogoUrl);
        AppendScopePage(html, proposal, currency, culture, headerLogoUrl, watermarkLogoUrl);
        AppendCommercialPage(html, proposal, currency, culture, headerLogoUrl, watermarkLogoUrl);
        for (var index = 0; index < activeSections.Count; index++)
            AppendCustomSectionPage(
                html,
                activeSections[index],
                index + 4,
                headerLogoUrl,
                watermarkLogoUrl);
        AppendClosingPage(
            html,
            proposal,
            currency,
            culture,
            headerLogoUrl,
            watermarkLogoUrl,
            activeSections.Count + 4);
        html.Append("</body></html>");
        return html.ToString();
    }

    private static void AppendDocumentStart(StringBuilder html)
    {
        html.Append("""
<!doctype html>
<html lang="pt-BR">
<head>
  <meta charset="utf-8" />
  <title>Proposta comercial</title>
  <style>
    @page { size: A4; margin: 0; }
    * { box-sizing: border-box; }

    body {
      margin: 0;
      background: #e8e9ee;
      color: #5f6677;
      font-family: Arial, Helvetica, sans-serif;
      line-height: 1.55;
      -webkit-print-color-adjust: exact;
      print-color-adjust: exact;
    }

    .page {
      position: relative;
      min-height: 297mm;
      padding: 19mm 20mm 26mm;
      overflow: visible;
      break-after: page;
      background: #efeff2;
    }

    .page::after {
      content: "";
      position: absolute;
      left: 0;
      right: 0;
      bottom: 0;
      height: 4mm;
      background: #050505;
    }

    .watermark {
      position: absolute;
      right: 10mm;
      bottom: 12mm;
      width: 88mm;
      height: auto;
      opacity: .08;
      pointer-events: none;
      z-index: 1;
      object-fit: contain;
    }

    .content {
      position: relative;
      z-index: 2;
    }

    .header {
      display: grid;
      grid-template-columns: 1fr 1fr auto;
      gap: 14mm;
      align-items: start;
      padding: 6mm 0 10mm;
      border-bottom: 1px solid #d4d5da;
      margin-bottom: 18mm;
    }

    .header-col strong {
      display: block;
      color: #141c43;
      font-size: 14px;
      font-weight: 700;
      margin-bottom: 5px;
    }

    .header-col span {
      display: block;
      color: #8a8f9c;
      font-size: 8.8pt;
      line-height: 1.55;
    }

    .header-logo {
      justify-self: end;
      align-self: start;
      width: 132px;
      max-width: 132px;
      height: auto;
      object-fit: contain;
      display: block;
    }

    .cover {
      padding-top: 8mm;
    }

    .cover-title {
      margin: 0;
      color: #141c43;
      font-size: 31pt;
      line-height: .98;
      font-weight: 800;
      letter-spacing: -.03em;
      text-transform: uppercase;
    }

    .cover-subtitle {
      margin: 10px 0 18px;
      color: #1e2448;
      font-size: 23pt;
      line-height: 1.14;
      font-weight: 500;
      letter-spacing: -.025em;
      max-width: 148mm;
    }

    .summary-title {
      margin: 8px 0 6px;
      color: #606677;
      font-size: 12.8pt;
      font-weight: 700;
    }

    .summary-list {
      margin: 0;
      padding-left: 0;
      list-style: none;
      color: #686e7d;
      font-size: 12.6pt;
      line-height: 1.55;
    }

    .summary-list li {
      margin: 2px 0;
    }

    .section-title {
      margin: 0 0 16px;
      color: #141c43;
      font-size: 26pt;
      line-height: 1.05;
      font-weight: 800;
      letter-spacing: -.03em;
    }

    .section-title .index {
      color: #141c43;
      margin-right: 8px;
    }

    .paragraph {
      margin: 0 0 18px;
      font-size: 13.5pt;
      color: #5d6475;
      line-height: 1.72;
      max-width: 156mm;
    }

    .table-note {
      margin: 0 0 12px;
      font-size: 13pt;
      color: #5d6475;
      line-height: 1.65;
      max-width: 156mm;
    }

    /* Identidade do documento na capa: para quem, qual versao, ate quando. */
    .cover-identity {
      margin: 18px 0 26px;
      max-width: 120mm;
    }

    .cover-identity td {
      font-size: 11.5pt;
    }

    /* A contrapartida fica colada na descricao do item: "sem cobranca" precisa dizer
       o que a empresa recebe em troca, ou o documento conta so metade do acordo. */
    .item-consideration {
      display: inline-block;
      margin-top: 4px;
      color: #5d6475;
      font-size: 10.5pt;
      font-style: italic;
    }

    table.doc-table {
      width: 100%;
      border-collapse: collapse;
      table-layout: fixed;
      margin-top: 8px;
      background: transparent;
      color: #202534;
    }

    .doc-table th,
    .doc-table td {
      border: 1px solid #cfcfd4;
      padding: 10px 12px;
      vertical-align: middle;
      font-size: 11.8pt;
      line-height: 1.35;
      word-wrap: break-word;
    }

    .doc-table thead th {
      background: transparent;
      color: #1e2330;
      font-size: 11.4pt;
      font-weight: 700;
      text-align: center;
      border-top: 3px solid #1c1d21;
      border-bottom: 1px solid #1c1d21;
    }

    .doc-table td {
      background: transparent;
      color: #232834;
    }

    .doc-table td.center,
    .doc-table th.center {
      text-align: center;
    }

    .doc-table td.right,
    .doc-table th.right {
      text-align: right;
    }

    .bullet-list {
      margin: 0 0 18px;
      padding-left: 20px;
      color: #5d6475;
      font-size: 13.5pt;
      line-height: 1.65;
      max-width: 156mm;
    }

    .bullet-list li {
      margin-bottom: 7px;
    }

    .investment-highlight {
      margin: 0 0 18px;
      font-size: 14pt;
      color: #5d6475;
      line-height: 1.6;
    }

    .investment-highlight strong {
      color: #5f6677;
      font-size: 19pt;
      font-weight: 800;
    }

    .closing-strong {
      margin-top: 18px;
      color: #5d6475;
      font-size: 14pt;
      font-weight: 800;
      line-height: 1.45;
      max-width: 156mm;
    }

    @media screen {
      body { padding: 24px; }
      .page {
        max-width: 210mm;
        margin: 0 auto 24px;
        box-shadow: 0 20px 60px rgba(20, 24, 38, .14);
      }
    }
  </style>
</head>
<body>
""");
    }

    private static void AppendPageStart(StringBuilder html, string headerLogoUrl, string watermarkLogoUrl)
    {
        html.Append($"""
<section class="page">
  <img class="watermark" src="{watermarkLogoUrl}" alt="" />
  <div class="content">
""");
        AppendHeader(html, headerLogoUrl);
    }

    private static void AppendPageEnd(StringBuilder html)
    {
        html.Append("""
  </div>
</section>
""");
    }

    private static void AppendHeader(StringBuilder html, string headerLogoUrl)
    {
        html.Append($"""
<div class="header">
  <div class="header-col">
    <strong>BeTre</strong>
    <span>Rua Orphelia Sette Beraldin,</span>
    <span>43 - Ganchinho, Curitiba - PR,</span>
    <span>81935-425</span>
  </div>
  <div class="header-col">
    <span>comercial@betre.com.br</span>
    <span>(41) 99654 - 8572</span>
    <span>www.betre.com.br</span>
  </div>
  <img class="header-logo" src="{headerLogoUrl}" alt="BeTre" />
</div>
""");
    }

    private static void AppendCoverPage(
        StringBuilder html,
        ProposalDocumentSnapshot snapshot,
        string currency,
        CultureInfo culture,
        string headerLogoUrl,
        string watermarkLogoUrl,
        IReadOnlyCollection<ProposalSectionDto> sections)
    {
        var proposal = snapshot.Proposal;
        AppendPageStart(html, headerLogoUrl, watermarkLogoUrl);

        html.Append($"""
<div class="cover">
  <h1 class="cover-title">PROPOSTA COMERCIAL</h1>
  <p class="cover-subtitle">Estrutura comercial da proposta e condições para aprovação</p>
  <table class="doc-table cover-identity">
    <tbody>
      <tr><td>Cliente</td><td class="right">{Encode(snapshot.Client.CompanyName ?? "-")}</td></tr>
      {(string.IsNullOrWhiteSpace(snapshot.Client.ContactName)
        ? ""
        : $"""<tr><td>Contato</td><td class="right">{Encode(snapshot.Client.ContactName)}</td></tr>""")}
      {(string.IsNullOrWhiteSpace(snapshot.Client.OpportunityTitle)
        ? ""
        : $"""<tr><td>Negócio</td><td class="right">{Encode(snapshot.Client.OpportunityTitle)}</td></tr>""")}
      <tr><td>Versão</td><td class="right">v{proposal.Version}</td></tr>
      <tr><td>Emitida em</td><td class="right">{snapshot.GeneratedAt.ToString("dd/MM/yyyy", culture)}</td></tr>
      <tr><td>Válida até</td><td class="right">{(proposal.ValidUntil?.ToString("dd/MM/yyyy", culture) ?? "sem data de validade")}</td></tr>
      <tr><td>Moeda</td><td class="right">{Encode(currency)}</td></tr>
    </tbody>
  </table>
  <p class="summary-title">Sumário</p>
  <ul class="summary-list">
    <li>1. Introdução e Contextualização</li>
    <li>2. Escopo do Projeto</li>
    <li>3. Investimento e Condições Comerciais</li>
""");

        var index = 4;
        foreach (var section in sections)
            html.Append($"    <li>{index++}. {Encode(section.Title)}</li>\n");

        html.Append($"""
    <li>{index}. Resumo e Próximos Passos</li>
  </ul>
</div>
""");

        AppendPageEnd(html);
    }

    private static void AppendContextPage(
        StringBuilder html,
        ProposalDocumentSnapshot snapshot,
        string currency,
        CultureInfo culture,
        string headerLogoUrl,
        string watermarkLogoUrl)
    {
        var proposal = snapshot.Proposal;
        AppendPageStart(html, headerLogoUrl, watermarkLogoUrl);

        html.Append("""
<h2 class="section-title"><span class="index">1.</span>Introdução e Contextualização</h2>
""");

        html.Append($"""
<p class="paragraph">
A presente proposta formaliza a estimativa comercial desta oportunidade: o escopo previsto,
os itens que o compõem e as condições necessárias para viabilizar a entrega. O que está aqui é
o conteúdo desta versão, congelado na emissão — versões seguintes vêm em documento próprio.
</p>
""");

        if (!string.IsNullOrWhiteSpace(proposal.Notes))
        {
            html.Append($"""
<p class="paragraph">
{Encode(proposal.Notes)}
</p>
""");
        }

        html.Append($"""
<p class="paragraph">
A estratégia recomendada para este momento é evoluir a proposta de forma objetiva,
com clareza sobre investimento, composição comercial, validade e próximos passos,
permitindo aprovação mais segura e alinhamento entre as partes.
</p>
<p class="paragraph">
Esta proposta foi elaborada com as informações disponíveis na data de emissão. Caso sejam
identificadas novas necessidades, itens adicionais, ajustes relevantes de escopo ou novas
premissas comerciais, os valores e as condições poderão ser reavaliados em comum acordo — e o
resultado virá como uma versão nova, sem alterar este documento.
</p>
""");

        AppendPageEnd(html);
    }

    private static void AppendScopePage(
        StringBuilder html,
        ProposalDetailsDto proposal,
        string currency,
        CultureInfo culture,
        string headerLogoUrl,
        string watermarkLogoUrl)
    {
        AppendPageStart(html, headerLogoUrl, watermarkLogoUrl);

        var columns = 3
            + (proposal.ShowItemUnitPrices ? 1 : 0)
            + (proposal.ShowItemTotals ? 1 : 0);

        html.Append("""
<h2 class="section-title"><span class="index">2.</span>Escopo do Projeto</h2>
<p class="table-note">
Composição comercial desta versão, na ordem em que foi estruturada. A coluna “Cobrança” diz
como cada item é cobrado: uma vez, por ciclo, ou sem cobrança.
</p>
""");

        html.Append($"""
<table class="doc-table">
  <thead>
    <tr>
      <th style="width: 21%;">Módulo / Item</th>
      <th>Descrição</th>
      <th class="center" style="width: 15%;">Cobrança</th>
      <th class="center" style="width: 10%;">Qtd.</th>
      {(proposal.ShowItemUnitPrices ? """<th class="right" style="width: 15%;">Valor unit.</th>""" : "")}
      {(proposal.ShowItemTotals ? """<th class="right" style="width: 15%;">Total</th>""" : "")}
    </tr>
  </thead>
  <tbody>
""");

        foreach (var item in proposal.Items)
        {
            var nonFinancial = string.Equals(
                item.Nature,
                nameof(ProposalItemNature.NonFinancial),
                StringComparison.OrdinalIgnoreCase);

            html.Append($"""
    <tr>
      <td>{Encode(item.Title)}</td>
      <td>{Encode(item.Description ?? item.ServiceCatalogItemName ?? "-")}{ConsiderationNote(item)}</td>
      <td class="center">{Encode(ChargeLabel(item))}</td>
      <td class="center">{(nonFinancial ? "—" : item.Quantity.ToString("N2", culture))}</td>
      {(proposal.ShowItemUnitPrices
        ? $"""<td class="right">{(nonFinancial ? "—" : FormatMoney(item.UnitPrice, currency, culture))}</td>"""
        : "")}
      {(proposal.ShowItemTotals
        ? $"""<td class="right">{(nonFinancial ? "—" : FormatMoney(item.Total, currency, culture))}</td>"""
        : "")}
    </tr>
""");
        }

        if (proposal.Items.Count == 0)
        {
            html.Append($"""
    <tr>
      <td colspan="{columns}" class="center">Nenhum item comercial foi adicionado à proposta.</td>
    </tr>
""");
        }

        html.Append("""
  </tbody>
</table>
""");

        if (proposal.Items.Any(IsRecurring))
        {
            html.Append("""
<p class="table-note">
Itens recorrentes são apresentados pelo valor de <strong>um ciclo</strong>, com a periodicidade
ao lado. O total desta proposta soma um ciclo de cada recorrente — multiplicar pelo prazo é
decisão de quem lê, com a informação à vista.
</p>
""");
        }

        if (proposal.Items.Any(item => string.Equals(
                item.Nature, nameof(ProposalItemNature.NonFinancial), StringComparison.OrdinalIgnoreCase)))
        {
            html.Append("""
<p class="table-note">
Itens sem cobrança <strong>não entram nos totais</strong>. Zero seria um preço; a ausência é a
verdade — a contrapartida acordada está descrita ao lado de cada um.
</p>
""");
        }

        AppendPageEnd(html);
    }

    private static string ChargeLabel(ProposalItemDto item)
    {
        if (string.Equals(item.Nature, nameof(ProposalItemNature.NonFinancial), StringComparison.OrdinalIgnoreCase))
            return "Sem cobrança";

        if (!IsRecurring(item))
            return "Única";

        var cadence = FrequencyLabel(item.RecurrenceFrequency, item.RecurrenceInterval);
        var horizon = item.IsIndefinite
            ? ", por prazo indeterminado"
            : item.RecurrenceCycleCount is { } cycles
                ? $", por {cycles} ciclo(s)"
                : item.RecurrenceEndAt is { } endsAt
                    ? $", até {endsAt:dd/MM/yyyy}"
                    : string.Empty;

        return $"{cadence}{horizon}";
    }

    private static bool IsRecurring(ProposalItemDto item) =>
        string.Equals(item.Nature, nameof(ProposalItemNature.Recurring), StringComparison.OrdinalIgnoreCase);

    private static string FrequencyLabel(string? frequency, int? interval)
    {
        var every = interval is > 1 ? $"a cada {interval} " : string.Empty;

        var unit = frequency switch
        {
            nameof(OpportunityRevenueRecurrence.Daily) => interval is > 1 ? "dias" : "Diária",
            nameof(OpportunityRevenueRecurrence.Weekly) => interval is > 1 ? "semanas" : "Semanal",
            nameof(OpportunityRevenueRecurrence.Monthly) => interval is > 1 ? "meses" : "Mensal",
            nameof(OpportunityRevenueRecurrence.Quarterly) => interval is > 1 ? "trimestres" : "Trimestral",
            nameof(OpportunityRevenueRecurrence.SemiAnnual) => interval is > 1 ? "semestres" : "Semestral",
            nameof(OpportunityRevenueRecurrence.Annual) => interval is > 1 ? "anos" : "Anual",
            null or "" => "Recorrente",
            _ => frequency
        };

        return $"{every}{unit}";
    }

    private static string ConsiderationNote(ProposalItemDto item)
    {
        if (string.IsNullOrWhiteSpace(item.Consideration))
            return string.Empty;

        var label = item.Consideration switch
        {
            "Case" => "case de sucesso",
            "Testimonial" => "depoimento",
            "Referral" => "indicação",
            "Partnership" => "parceria",
            "MarketAccess" => "acesso a mercado",
            "Validation" => "validação",
            _ => "contrapartida acordada"
        };

        return $"""<br /><span class="item-consideration">Contrapartida: {Encode(label)}</span>""";
    }

    private static void AppendCommercialPage(
        StringBuilder html,
        ProposalDetailsDto proposal,
        string currency,
        CultureInfo culture,
        string headerLogoUrl,
        string watermarkLogoUrl)
    {
        AppendPageStart(html, headerLogoUrl, watermarkLogoUrl);

        html.Append("""
<h2 class="section-title"><span class="index">3.</span>Investimento e Condições Comerciais</h2>
""");

        html.Append($"""
<p class="investment-highlight">
Investimento total estimado para esta proposta: <strong>{FormatMoney(proposal.FinalPrice, currency, culture)}</strong>
</p>
<p class="paragraph">
Condição comercial: os valores abaixo são os desta versão, congelados na emissão. Uma
renegociação não os altera — ela abre a versão seguinte, com documento próprio.
</p>
<p class="paragraph">
O resumo financeiro abaixo apresenta a composição consolidada da proposta.
</p>
""");

        html.Append("""
<table class="doc-table">
  <thead>
    <tr>
      <th>Descrição</th>
      <th class="right" style="width: 28%;">Valor</th>
    </tr>
  </thead>
  <tbody>
""");

        if (proposal.ShowInternalCosts)
        {
            html.Append($"""
    <tr>
      <td>Custo total</td>
      <td class="right">{FormatMoney(proposal.TotalCost, currency, culture)}</td>
    </tr>
""");
        }

        if (proposal.ShowMarkup)
        {
            html.Append($"""
    <tr>
      <td>Markup</td>
      <td class="right">{proposal.MarkupPercent.ToString("N2", culture)}%</td>
    </tr>
""");
        }

        html.Append($"""
    <tr>
      <td>Preço bruto</td>
      <td class="right">{FormatMoney(proposal.GrossPrice, currency, culture)}</td>
    </tr>
    <tr>
      <td>Desconto{FormatDescription(proposal.DiscountDescription)}</td>
      <td class="right">- {FormatMoney(proposal.DiscountAmount, currency, culture)}</td>
    </tr>
    <tr>
      <td>Ajuste{FormatDescription(proposal.AdjustmentDescription)}</td>
      <td class="right">+ {FormatMoney(proposal.AdjustmentAmount, currency, culture)}</td>
    </tr>
    <tr>
      <td><strong>Preço final</strong></td>
      <td class="right"><strong>{FormatMoney(proposal.FinalPrice, currency, culture)}</strong></td>
    </tr>
    <tr>
      <td>Validade</td>
      <td class="right">{(proposal.ValidUntil?.ToString("dd/MM/yyyy", culture) ?? "sem data de validade")}</td>
    </tr>
""");

        html.Append("""
  </tbody>
</table>
""");

        AppendPageEnd(html);
    }

    private static void AppendCustomSectionPage(
        StringBuilder html,
        ProposalSectionDto section,
        int sectionNumber,
        string headerLogoUrl,
        string watermarkLogoUrl)
    {
        AppendPageStart(html, headerLogoUrl, watermarkLogoUrl);
        var content = FormatSectionContent(section);

        html.Append($"""
<h2 class="section-title"><span class="index">{sectionNumber}.</span>{Encode(section.Title)}</h2>
<div class="paragraph">{content}</div>
""");
        AppendPageEnd(html);
    }

    private static string FormatDescription(string? description)
    {
        return string.IsNullOrWhiteSpace(description) ? "" : $" - {Encode(description)}";
    }

    private static string FormatSectionContent(ProposalSectionDto section)
    {
        var lines = section.Content
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .ToArray();

        if (string.Equals(section.Type, "List", StringComparison.OrdinalIgnoreCase))
            return $"<ul>{string.Join("", lines.Select(line => $"<li>{FormatInline(line.TrimStart('-', '*', ' '))}</li>"))}</ul>";

        if (string.Equals(section.Type, "Table", StringComparison.OrdinalIgnoreCase))
        {
            var rows = lines
                .Select(line => line.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                .Where(columns => columns.Length > 0)
                .ToArray();
            if (rows.Length > 0)
                return $"<table class=\"doc-table\"><tbody>{string.Join("", rows.Select(row => $"<tr>{string.Join("", row.Select(column => $"<td>{FormatInline(column)}</td>"))}</tr>"))}</tbody></table>";
        }

        if (string.Equals(section.Type, "RichText", StringComparison.OrdinalIgnoreCase))
            return FormatRichContent(section.Content);

        return FormatInline(section.Content)
            .Replace("\r\n", "<br />", StringComparison.Ordinal)
            .Replace("\n", "<br />", StringComparison.Ordinal);
    }

    private static string FormatRichContent(string content)
    {
        if (LooksLikeHtml(content))
            return RichTextSanitizer.Sanitize(content)
                .Replace("<table>", "<table class=\"doc-table\">", StringComparison.OrdinalIgnoreCase)
                .Replace("<b>", "<strong>", StringComparison.OrdinalIgnoreCase)
                .Replace("</b>", "</strong>", StringComparison.OrdinalIgnoreCase)
                .Replace("<i>", "<em>", StringComparison.OrdinalIgnoreCase)
                .Replace("</i>", "</em>", StringComparison.OrdinalIgnoreCase);

        var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
        var html = new StringBuilder();
        for (var index = 0; index < lines.Length;)
        {
            var line = lines[index].Trim();
            if (line.Length == 0)
            {
                index++;
                continue;
            }

            if (line.StartsWith('|') && index + 1 < lines.Length && lines[index + 1].Contains("---", StringComparison.Ordinal))
            {
                var rows = new List<string[]>
                {
                    line.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                };
                index += 2;
                while (index < lines.Length && lines[index].TrimStart().StartsWith('|'))
                {
                    rows.Add(lines[index].Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
                    index++;
                }
                html.Append("<table class=\"doc-table\"><tbody>");
                for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
                {
                    html.Append("<tr>");
                    foreach (var cell in rows[rowIndex])
                        html.Append(rowIndex == 0 ? $"<th>{FormatInline(cell)}</th>" : $"<td>{FormatInline(cell)}</td>");
                    html.Append("</tr>");
                }
                html.Append("</tbody></table>");
                continue;
            }

            var ordered = Regex.IsMatch(line, @"^\d+\.\s+");
            if (ordered || Regex.IsMatch(line, @"^[-*]\s+"))
            {
                html.Append(ordered ? "<ol>" : "<ul>");
                while (index < lines.Length)
                {
                    var item = lines[index].Trim();
                    var matches = ordered ? Regex.IsMatch(item, @"^\d+\.\s+") : Regex.IsMatch(item, @"^[-*]\s+");
                    if (!matches) break;
                    html.Append($"<li>{FormatInline(Regex.Replace(item, ordered ? @"^\d+\.\s+" : @"^[-*]\s+", ""))}</li>");
                    index++;
                }
                html.Append(ordered ? "</ol>" : "</ul>");
                continue;
            }

            if (line.StartsWith("## ", StringComparison.Ordinal))
                html.Append($"<h3>{FormatInline(line[3..])}</h3>");
            else
                html.Append($"<p>{FormatInline(line)}</p>");
            index++;
        }
        return html.ToString();
    }

    private static bool LooksLikeHtml(string content)
    {
        return Regex.IsMatch(content, @"</?(p|div|br|strong|b|em|i|u|h[1-6]|ul|ol|li|table|thead|tbody|tr|th|td)\b", RegexOptions.IgnoreCase);
    }

    private static string BuildProposalEmailHtml(ProposalDetailsDto proposal, CultureInfo culture)
    {
        return $"""
<p>Olá,</p>
<p>Segue em anexo a proposta comercial v{proposal.Version} em PDF.</p>
<p><strong>Valor final:</strong> {FormatMoney(proposal.FinalPrice, proposal.Currency, culture)}</p>
<p>Atenciosamente,<br />Crm_BeTre</p>
""";
    }

    private byte[] BuildProposalPdfBytes(string documentHtml, ProposalDetailsDto proposal, string currency, CultureInfo culture)
    {
        var renderedPdf = TryBuildPdfFromHtml(documentHtml);
        if (renderedPdf is { Length: > 0 })
            return renderedPdf;

        var lines = new List<string>
        {
            "PROPOSTA COMERCIAL",
            $"Versao: v{proposal.Version}",
            $"Moeda: {currency}",
            $"Validade: {(proposal.ValidUntil is null ? "-" : proposal.ValidUntil.Value.ToString("dd/MM/yyyy", culture))}",
            $"Custo total: {FormatMoney(proposal.TotalCost, currency, culture)}",
            $"Preco bruto: {FormatMoney(proposal.GrossPrice, currency, culture)}",
            $"Desconto: {FormatMoney(proposal.DiscountAmount, currency, culture)}",
            $"Ajuste: {FormatMoney(proposal.AdjustmentAmount, currency, culture)}",
            $"Preco final: {FormatMoney(proposal.FinalPrice, currency, culture)}",
            "",
            "Itens comerciais"
        };

        foreach (var item in proposal.Items)
        {
            lines.Add($"{item.Title} - {item.Quantity:0.##} x {FormatMoney(item.UnitPrice, currency, culture)} = {FormatMoney(item.Total, currency, culture)}");
            if (!string.IsNullOrWhiteSpace(item.Description))
                lines.Add($"  {item.Description}");
        }

        if (proposal.Sections.Any(x => x.IsActive))
        {
            lines.Add("");
            lines.Add("Secoes adicionais");
            foreach (var section in proposal.Sections.Where(x => x.IsActive).OrderBy(x => x.SortOrder))
            {
                lines.Add(section.Title);
                foreach (var sectionLine in StripHtml(section.Content).Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
                    lines.Add($"  {sectionLine.Trim()}");
            }
        }

        return BuildSimplePdf(lines);
    }

    private byte[]? TryBuildPdfFromHtml(string html)
    {
        var browserPath = _browser.ResolveExecutable();
        if (string.IsNullOrWhiteSpace(browserPath))
            return null;

        var tempDir = Path.Combine(Path.GetTempPath(), "betre-proposals", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        var htmlPath = Path.Combine(tempDir, "proposal.html");
        var pdfPath = Path.Combine(tempDir, "proposal.pdf");

        try
        {
            File.WriteAllText(htmlPath, html, Encoding.UTF8);

            using var process = new Process();
            process.StartInfo = new ProcessStartInfo(browserPath)
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            process.StartInfo.ArgumentList.Add("--headless");
            process.StartInfo.ArgumentList.Add("--disable-gpu");
            process.StartInfo.ArgumentList.Add("--disable-dev-shm-usage");
            process.StartInfo.ArgumentList.Add("--no-sandbox");
            process.StartInfo.ArgumentList.Add($"--print-to-pdf={pdfPath}");
            process.StartInfo.ArgumentList.Add(new Uri(htmlPath).AbsoluteUri);

            if (!process.Start())
                return null;

            if (!process.WaitForExit(30000))
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                return null;
            }

            return File.Exists(pdfPath) ? File.ReadAllBytes(pdfPath) : null;
        }
        catch
        {
            return null;
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }

    private static string StripHtml(string value)
    {
        return WebUtility.HtmlDecode(Regex.Replace(value, "<[^>]+>", " "));
    }

    private static byte[] BuildSimplePdf(IReadOnlyList<string> sourceLines)
    {
        const int maxLinesPerPage = 42;
        var pages = sourceLines
            .Select(CleanPdfText)
            .Chunk(maxLinesPerPage)
            .Select(x => x.ToArray())
            .ToArray();
        if (pages.Length == 0)
            pages = new[] { new[] { "Proposta comercial" } };

        var objects = new List<string>();
        var pageObjectIds = new List<int>();
        var fontObjectId = 3 + (pages.Length * 2);

        objects.Add("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        objects.Add("");

        for (var pageIndex = 0; pageIndex < pages.Length; pageIndex++)
        {
            var pageObjectId = 3 + (pageIndex * 2);
            var contentObjectId = pageObjectId + 1;
            pageObjectIds.Add(pageObjectId);
            objects.Add($"{pageObjectId} 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 {fontObjectId} 0 R >> >> /Contents {contentObjectId} 0 R >>\nendobj\n");

            var stream = new StringBuilder();
            stream.Append("BT /F1 11 Tf 50 790 Td 15 TL ");
            foreach (var line in pages[pageIndex])
                stream.Append($"({EscapePdfText(line)}) Tj T* ");
            stream.Append("ET");
            objects.Add($"{contentObjectId} 0 obj\n<< /Length {Encoding.Latin1.GetByteCount(stream.ToString())} >>\nstream\n{stream}\nendstream\nendobj\n");
        }

        objects[1] = $"2 0 obj\n<< /Type /Pages /Kids [{string.Join(" ", pageObjectIds.Select(id => $"{id} 0 R"))}] /Count {pages.Length} >>\nendobj\n";
        objects.Add($"{fontObjectId} 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n");

        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int> { 0 };
        foreach (var obj in objects)
        {
            offsets.Add(Encoding.Latin1.GetByteCount(pdf.ToString()));
            pdf.Append(obj);
        }

        var xrefOffset = Encoding.Latin1.GetByteCount(pdf.ToString());
        pdf.Append($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1))
            pdf.Append($"{offset:0000000000} 00000 n \n");
        pdf.Append($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF");
        return Encoding.Latin1.GetBytes(pdf.ToString());
    }

    private static string CleanPdfText(string value)
    {
        var normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
                continue;
            builder.Append(ch <= 255 ? ch : '?');
        }
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    private static string EscapePdfText(string value)
    {
        return value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("(", "\\(", StringComparison.Ordinal)
            .Replace(")", "\\)", StringComparison.Ordinal);
    }

    private static string FormatInline(string value)
    {
        var encoded = Encode(value);
        encoded = Regex.Replace(encoded, @"\*\*(.+?)\*\*", "<strong>$1</strong>");
        return Regex.Replace(encoded, @"(?<!\*)\*(?!\*)(.+?)(?<!\*)\*(?!\*)", "<em>$1</em>");
    }

    private static void AppendClosingPage(
        StringBuilder html,
        ProposalDetailsDto proposal,
        string currency,
        CultureInfo culture,
        string headerLogoUrl,
        string watermarkLogoUrl,
        int sectionNumber)
    {
        AppendPageStart(html, headerLogoUrl, watermarkLogoUrl);

        html.Append($"""
<h2 class="section-title"><span class="index">{sectionNumber}.</span>Resumo e Próximos Passos</h2>
""");

        html.Append($"""
<p class="paragraph">
Esta proposta considera os itens comerciais estruturados até aqui, com investimento estimado em
{FormatMoney(proposal.FinalPrice, currency, culture)} e condições definidas com base na configuração
atual registrada no CRM.
</p>
<p class="paragraph">
A recomendação é seguir com uma aprovação objetiva desta versão, permitindo o alinhamento final
das premissas, da execução comercial e dos próximos passos de formalização.
</p>
""");

        html.Append("""
<p class="paragraph">Próximos passos sugeridos</p>
<ul class="bullet-list">
  <li>Validação desta proposta comercial.</li>
  <li>Alinhamento final de escopo, premissas e itens comerciais.</li>
  <li>Aprovação formal e continuidade do fluxo comercial.</li>
  <li>Registro dos próximos marcos operacionais conforme andamento da negociação.</li>
</ul>
<p class="closing-strong">
Agradecemos a oportunidade de estruturar esta proposta. Seguimos à disposição para ajustes
comerciais, refinamentos de escopo e continuidade da conversa.
</p>
""");

        AppendPageEnd(html);
    }

    private static string FormatMoney(decimal value, string currency, CultureInfo culture)
    {
        return string.Equals(currency, "BRL", StringComparison.OrdinalIgnoreCase)
            ? value.ToString("C", culture)
            : string.Create(culture, $"{currency} {value:N2}");
    }

}
