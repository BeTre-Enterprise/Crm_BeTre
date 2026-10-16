using BeTre.Leads.Domain.ImportantDates;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Tests.ImportantDates;

public sealed class ImportantDateDomainTests
{
    private static readonly Guid Contato = Guid.NewGuid();
    private static readonly Guid Empresa = Guid.NewGuid();

    [Fact]
    public void O_aniversario_existe_sem_o_ano_de_nascimento()
    {
        var date = PartialDate.Create(14, 3, null);

        Assert.Equal(14, date.Day);
        Assert.Equal(3, date.Month);
        Assert.Null(date.Year);
        Assert.Equal("14/03", date.ToString());
    }

    [Fact]
    public void O_ano_e_aceito_quando_alguem_tem_finalidade_para_ele()
    {
        var date = PartialDate.Create(14, 3, 1990);

        Assert.Equal(1990, date.Year);
        Assert.Equal("14/03/1990", date.ToString());
    }

    [Fact]
    public void Vinte_e_nove_de_fevereiro_e_uma_data_valida_sem_ano()
    {

        var date = PartialDate.Create(29, 2, null);

        Assert.Equal(29, date.Day);
        Assert.Equal(2, date.Month);
    }

    [Theory]
    [InlineData(31, 2)]
    [InlineData(30, 2)]
    [InlineData(31, 4)]
    [InlineData(31, 6)]
    [InlineData(32, 1)]
    [InlineData(0, 1)]
    public void Data_que_nao_existe_no_calendario_e_recusada(int day, int month)
    {

        Assert.Throws<DomainException>(() => PartialDate.Create(day, month, null));
    }

    [Fact]
    public void Vinte_e_nove_de_fevereiro_com_ano_comum_e_recusado()
    {

        Assert.Throws<DomainException>(() => PartialDate.Create(29, 2, 2025));
        PartialDate.Create(29, 2, 2024);
    }

    [Theory]
    [InlineData(13)]
    [InlineData(0)]
    public void Mes_fora_do_calendario_e_recusado(int month)
    {
        Assert.Throws<DomainException>(() => PartialDate.Create(10, month, null));
    }

    [Fact]
    public void A_proxima_ocorrencia_de_29_02_em_ano_comum_cai_em_28()
    {

        var date = PartialDate.Create(29, 2, null);

        Assert.Equal(new DateOnly(2026, 2, 28), date.NextOccurrence(new DateOnly(2026, 1, 10)));
        Assert.Equal(new DateOnly(2028, 2, 29), date.NextOccurrence(new DateOnly(2027, 3, 1)));
    }

    [Fact]
    public void A_proxima_ocorrencia_pula_para_o_ano_seguinte_quando_a_data_ja_passou()
    {
        var date = PartialDate.Create(14, 3, null);

        Assert.Equal(new DateOnly(2027, 3, 14), date.NextOccurrence(new DateOnly(2026, 6, 1)));
    }

    [Fact]
    public void A_data_de_hoje_ainda_e_hoje()
    {

        var date = PartialDate.Create(14, 3, null);

        Assert.Equal(new DateOnly(2026, 3, 14), date.NextOccurrence(new DateOnly(2026, 3, 14)));
    }

    [Fact]
    public void Empresa_nao_tem_aniversario_de_nascimento()
    {

        Assert.Throws<DomainException>(() => ImportantDate.ForCompany(
            Empresa, ImportantDateType.PersonBirthday, PartialDate.Create(1, 1, null), null, null, null));
    }

    [Fact]
    public void Pessoa_nao_tem_aniversario_de_fundacao()
    {
        Assert.Throws<DomainException>(() => ImportantDate.ForContact(
            Contato, ImportantDateType.CompanyAnniversary, PartialDate.Create(1, 1, null), null, null, null));
    }

    [Fact]
    public void A_data_pertence_a_um_dono_so()
    {
        var pessoal = ImportantDate.ForContact(
            Contato, ImportantDateType.PersonBirthday, PartialDate.Create(14, 3, null), null, null, null);

        Assert.Equal(Contato, pessoal.ContactId);
        Assert.Null(pessoal.CompanyId);

        var comercial = ImportantDate.ForCompany(
            Empresa, ImportantDateType.CompanyAnniversary, PartialDate.Create(1, 6, 2010), null, null, null);

        Assert.Equal(Empresa, comercial.CompanyId);
        Assert.Null(comercial.ContactId);
    }

    [Fact]
    public void Aniversario_de_pessoa_e_dado_pessoal_e_o_da_empresa_nao_e()
    {
        var pessoal = ImportantDate.ForContact(
            Contato, ImportantDateType.PersonBirthday, PartialDate.Create(14, 3, null), null, null, null);

        var comercial = ImportantDate.ForCompany(
            Empresa, ImportantDateType.CompanyAnniversary, PartialDate.Create(1, 6, null), null, null, null);

        Assert.True(pessoal.IsPersonalData);
        Assert.False(comercial.IsPersonalData);
    }

    [Fact]
    public void Uma_data_do_tipo_Other_precisa_dizer_o_que_e()
    {
        Assert.Throws<DomainException>(() => ImportantDate.ForCompany(
            Empresa, ImportantDateType.Other, PartialDate.Create(1, 6, null), null, null, null));

        var comRotulo = ImportantDate.ForCompany(
            Empresa, ImportantDateType.Other, PartialDate.Create(1, 6, null), "Renovação do contrato", null, null);

        Assert.Equal("Renovação do contrato", comRotulo.Label);
    }

    [Fact]
    public void Tipo_conhecido_nao_aceita_rotulo()
    {

        Assert.Throws<DomainException>(() => ImportantDate.ForContact(
            Contato, ImportantDateType.PersonBirthday, PartialDate.Create(14, 3, null), "niver", null, null));
    }

    [Fact]
    public void Desativar_tira_de_circulacao_sem_apagar_o_registro()
    {

        var date = ImportantDate.ForContact(
            Contato, ImportantDateType.PersonBirthday, PartialDate.Create(14, 3, null), null, "Ficha de cadastro", null);

        date.Deactivate();

        Assert.False(date.IsActive);
        Assert.Equal(14, date.Day);
        Assert.Equal("Ficha de cadastro", date.Source);

        date.Activate();
        Assert.True(date.IsActive);
    }

    [Fact]
    public void A_anonimizacao_apaga_o_dado_e_preserva_a_linha()
    {

        var date = ImportantDate.ForContact(
            Contato, ImportantDateType.PersonBirthday, PartialDate.Create(14, 3, 1990), null, "Informado por e-mail", null);

        date.Anonymize();

        Assert.Null(date.Year);
        Assert.Null(date.Source);
        Assert.False(date.IsActive);
        Assert.Equal(1, date.Day);
        Assert.Equal(1, date.Month);
        Assert.Equal(Contato, date.ContactId);
    }

    [Fact]
    public void Ano_fora_do_intervalo_aceito_e_recusado()
    {
        Assert.Throws<DomainException>(() => PartialDate.Create(1, 1, 1800));
        Assert.Throws<DomainException>(() => PartialDate.Create(1, 1, DateTime.UtcNow.Year + 1));
    }
}
