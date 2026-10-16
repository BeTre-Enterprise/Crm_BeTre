using BeTre.Leads.Domain.Communication;
using BeTre.Leads.Domain.Communication.Automation;
using BeTre.Leads.Domain.ImportantDates;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Tests.Communication;

public class AutomationDomainTests
{
    private static AutomationRule NewRule(int hour = 9) =>
        AutomationRule.Create("Aniversário", AutomationRuleType.PersonBirthday, Guid.NewGuid(), hour, null);

    [Fact]
    public void Regra_nasce_desligada()
    {

        Assert.False(NewRule().IsActive);
    }

    [Fact]
    public void A_hora_de_envio_segura_a_regra_ate_a_hora_certa()
    {
        var rule = NewRule(hour: 9);

        Assert.False(rule.IsDueAt(new TimeOnly(8, 59)));
        Assert.True(rule.IsDueAt(new TimeOnly(9, 0)));
        Assert.True(rule.IsDueAt(new TimeOnly(23, 30)));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(24)]
    public void Hora_fora_do_dia_e_recusada(int hour)
    {
        Assert.Throws<DomainException>(() => NewRule(hour));
    }

    [Theory]
    [InlineData(AutomationRuleType.PersonBirthday, ImportantDateType.PersonBirthday)]
    [InlineData(AutomationRuleType.CompanyAnniversary, ImportantDateType.CompanyAnniversary)]
    [InlineData(AutomationRuleType.RelationshipAnniversary, ImportantDateType.RelationshipStart)]
    public void Cada_tipo_de_regra_declara_que_data_procura(
        AutomationRuleType type,
        ImportantDateType expected)
    {

        var rule = AutomationRule.Create("Regra", type, Guid.NewGuid(), 9, null);

        Assert.Equal(expected, rule.TargetDateType);
    }

    [Fact]
    public void A_mesma_ocorrencia_produz_a_mesma_chave()
    {
        var ruleId = Guid.NewGuid();
        var contactId = Guid.NewGuid();

        Assert.Equal(
            DeliveryIdempotency.KeyFor(ruleId, contactId, 2026, CommunicationChannel.Email),
            DeliveryIdempotency.KeyFor(ruleId, contactId, 2026, CommunicationChannel.Email));
    }

    [Fact]
    public void Ano_diferente_produz_chave_diferente()
    {
        var ruleId = Guid.NewGuid();
        var contactId = Guid.NewGuid();

        Assert.NotEqual(
            DeliveryIdempotency.KeyFor(ruleId, contactId, 2026, CommunicationChannel.Email),
            DeliveryIdempotency.KeyFor(ruleId, contactId, 2027, CommunicationChannel.Email));
    }

    [Fact]
    public void Canal_diferente_produz_chave_diferente()
    {
        var ruleId = Guid.NewGuid();
        var contactId = Guid.NewGuid();

        Assert.NotEqual(
            DeliveryIdempotency.KeyFor(ruleId, contactId, 2026, CommunicationChannel.Email),
            DeliveryIdempotency.KeyFor(ruleId, contactId, 2026, CommunicationChannel.WhatsApp));
    }

    private static CommunicationDelivery NewDelivery() =>
        CommunicationDelivery.Schedule(
            Guid.NewGuid(), Guid.NewGuid(), 1, Guid.NewGuid(), null,
            CommunicationChannel.Email, CommunicationPurpose.CommercialRelationship,
            "chave", new DateOnly(2026, 5, 12));

    [Fact]
    public void Confirmar_o_mesmo_envio_duas_vezes_nao_muda_nada()
    {

        var delivery = NewDelivery();
        delivery.MarkSent();
        var firstSentAt = delivery.SentAt;

        delivery.MarkSent();

        Assert.Equal(1, delivery.Attempts);
        Assert.Equal(firstSentAt, delivery.SentAt);
    }

    [Fact]
    public void Envio_entregue_nunca_retenta()
    {
        var delivery = NewDelivery();
        delivery.MarkSent();

        Assert.False(delivery.CanRetry);
    }

    [Fact]
    public void So_falha_transitoria_e_retentavel()
    {
        var transient = NewDelivery();
        transient.MarkFailed(DeliveryFailureKind.Transient);
        Assert.True(transient.CanRetry);

        var permanent = NewDelivery();
        permanent.MarkFailed(DeliveryFailureKind.Permanent);

        Assert.False(permanent.CanRetry);

        var configuration = NewDelivery();
        configuration.MarkFailed(DeliveryFailureKind.Configuration);
        Assert.False(configuration.CanRetry);
    }

    [Fact]
    public void O_limite_de_tentativas_impede_o_laco()
    {
        var delivery = NewDelivery();

        for (var attempt = 0; attempt < CommunicationDelivery.MaxAttempts; attempt++)
            delivery.MarkFailed(DeliveryFailureKind.Transient);

        Assert.Equal(CommunicationDelivery.MaxAttempts, delivery.Attempts);
        Assert.False(delivery.CanRetry);
    }

    [Fact]
    public void Envio_pulado_nao_volta_a_ser_tentado()
    {
        var delivery = NewDelivery();
        delivery.MarkSkipped(DeliverySkipReason.NotAllowed);

        Assert.Throws<DomainException>(() => delivery.MarkSent());
        Assert.Throws<DomainException>(() => delivery.MarkFailed(DeliveryFailureKind.Transient));
    }

    [Fact]
    public void Envio_pulado_exige_motivo()
    {
        var delivery = NewDelivery();

        Assert.Throws<DomainException>(() => delivery.MarkSkipped(DeliverySkipReason.None));
    }

    [Fact]
    public void Envio_pendente_pode_ser_cancelado_e_entregue_nao()
    {
        var pending = NewDelivery();
        pending.Cancel(DeliverySkipReason.NotAllowed);
        Assert.Equal(DeliveryStatus.Cancelled, pending.Status);

        var sent = NewDelivery();
        sent.MarkSent();
        Assert.Throws<DomainException>(() => sent.Cancel(DeliverySkipReason.NotAllowed));
    }

    [Fact]
    public void Quem_nasceu_em_29_de_fevereiro_e_cumprimentado_todo_ano()
    {
        var date = PartialDate.Create(29, 2, null);

        Assert.True(date.OccursOn(new DateOnly(2028, 2, 29)));

        Assert.True(date.OccursOn(new DateOnly(2026, 2, 28)));
        Assert.False(date.OccursOn(new DateOnly(2026, 3, 1)));
    }

    [Fact]
    public void Data_comum_nao_cai_no_dia_errado()
    {
        var date = PartialDate.Create(28, 2, null);

        Assert.True(date.OccursOn(new DateOnly(2026, 2, 28)));
        Assert.False(date.OccursOn(new DateOnly(2028, 2, 29)));
    }

    [Fact]
    public void Dia_31_em_mes_de_30_cai_no_ultimo_dia()
    {
        var date = PartialDate.Create(31, 1, null);

        Assert.True(date.OccursOn(new DateOnly(2026, 1, 31)));
        Assert.False(date.OccursOn(new DateOnly(2026, 2, 28)));
    }

    [Fact]
    public void O_primeiro_nome_sai_do_nome_completo()
    {
        Assert.Equal("Ana", AutomationVariables.FirstNameOf("Ana Souza Lima"));
        Assert.Equal("Ana", AutomationVariables.FirstNameOf("Ana"));
        Assert.Equal("", AutomationVariables.FirstNameOf("   "));
    }

    [Fact]
    public void Toda_variavel_do_catalogo_tem_nome_valido_para_template()
    {

        var invalid = AutomationVariables.All
            .Where(name => !Domain.Communication.Templates.TemplateVariable.IsValidName(name))
            .ToArray();

        Assert.Empty(invalid);
    }
}
