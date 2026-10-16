using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Tests.Activities;

public sealed class ActivityRecurrenceTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly DateTime Due = new(2026, 3, 10, 14, 0, 0, DateTimeKind.Utc);

    private static Activity Recurring(
        ActivityRecurrence recurrence,
        int interval = 1,
        DateTime? until = null)
    {
        return Activity.Create(new ActivityDraft(
            ActivityType.FollowUp,
            "Follow-up semanal",
            DueAt: Due,
            StartAt: Due,
            EndAt: Due.AddMinutes(30),
            Recurrence: recurrence,
            RecurrenceInterval: interval,
            RecurrenceUntil: until,
            CompanyId: Company));
    }

    [Fact]
    public void Serie_nasce_ancorada_na_primeira_ocorrencia()
    {
        var activity = Recurring(ActivityRecurrence.Weekly);

        Assert.Equal(activity.Id, activity.SeriesId);
        Assert.Equal(1, activity.SeriesSequence);
    }

    [Fact]
    public void Atividade_avulsa_nao_pertence_a_serie_nenhuma()
    {
        var activity = Activity.Create(new ActivityDraft(
            ActivityType.Call, "Ligação única", DueAt: Due, CompanyId: Company));

        Assert.Null(activity.SeriesId);
        Assert.Equal(0, activity.SeriesSequence);
        Assert.Null(activity.PeekNextOccurrenceAt());
        Assert.Null(activity.BuildNextOccurrence());
    }

    [Theory]
    [InlineData(ActivityRecurrence.Daily, 1, 1)]
    [InlineData(ActivityRecurrence.Daily, 3, 3)]
    [InlineData(ActivityRecurrence.Weekly, 1, 7)]
    [InlineData(ActivityRecurrence.Weekly, 2, 14)]
    public void Frequencia_e_intervalo_deslocam_a_proxima_data(
        ActivityRecurrence recurrence,
        int interval,
        int expectedDays)
    {
        var activity = Recurring(recurrence, interval);

        Assert.Equal(Due.AddDays(expectedDays), activity.PeekNextOccurrenceAt());
    }

    [Fact]
    public void Mensal_anda_por_mes_e_nao_por_trinta_dias()
    {
        var activity = Recurring(ActivityRecurrence.Monthly);

        Assert.Equal(new DateTime(2026, 4, 10, 14, 0, 0, DateTimeKind.Utc), activity.PeekNextOccurrenceAt());
    }

    [Fact]
    public void Proxima_ocorrencia_preserva_a_duracao_do_compromisso()
    {
        var activity = Recurring(ActivityRecurrence.Weekly);
        var next = activity.BuildNextOccurrence()!;

        Assert.Equal(Due.AddDays(7), next.StartAt);
        Assert.Equal(Due.AddDays(7), next.DueAt);
        Assert.Equal(Due.AddDays(7).AddMinutes(30), next.EndAt);
        Assert.Equal(activity.SeriesId, next.SeriesId);
        Assert.Equal(2, next.SeriesSequence);
        Assert.Equal(ActivityStatus.Open, next.Status);
    }

    [Fact]
    public void Proxima_ocorrencia_nasce_sem_o_fato_consumado_da_anterior()
    {

        var activity = Activity.Create(new ActivityDraft(
            ActivityType.Call,
            "Ligação recorrente",
            OccurredAt: Due.AddHours(-2),
            DueAt: Due,
            Recurrence: ActivityRecurrence.Weekly,
            CompanyId: Company));

        var next = activity.BuildNextOccurrence()!;

        Assert.Null(next.OccurredAt);
        Assert.Null(next.CompletedAt);
        Assert.Null(next.Outcome);
    }

    [Fact]
    public void Serie_para_na_data_limite()
    {
        var activity = Recurring(ActivityRecurrence.Weekly, until: Due.AddDays(3));

        Assert.Null(activity.PeekNextOccurrenceAt());
        Assert.Null(activity.BuildNextOccurrence());
    }

    [Fact]
    public void Recorrencia_sem_data_agendada_e_recusada()
    {

        var draft = new ActivityDraft(
            ActivityType.FollowUp,
            "Sem data",
            Recurrence: ActivityRecurrence.Weekly,
            CompanyId: Company);

        Assert.Throws<DomainException>(() => Activity.Create(draft));
    }

    [Fact]
    public void Intervalo_zero_ou_negativo_e_recusado()
    {
        Assert.Throws<DomainException>(() => Recurring(ActivityRecurrence.Weekly, interval: 0));
        Assert.Throws<DomainException>(() => Recurring(ActivityRecurrence.Daily, interval: -2));
    }

    [Fact]
    public void Serie_diaria_tem_teto_e_nao_corre_para_sempre()
    {

        var last = ActivityRecurrenceRules.NextOccurrence(
            ActivityRecurrence.Daily,
            interval: 1,
            until: null,
            anchor: Due,
            currentSequence: ActivityRecurrenceRules.MaxSeriesOccurrences);

        Assert.Null(last);

        var beforeLast = ActivityRecurrenceRules.NextOccurrence(
            ActivityRecurrence.Daily,
            interval: 1,
            until: null,
            anchor: Due,
            currentSequence: ActivityRecurrenceRules.MaxSeriesOccurrences - 1);

        Assert.Equal(Due.AddDays(1), beforeLast);
    }

    [Fact]
    public void Duas_chamadas_pedem_sempre_a_mesma_posicao_da_serie()
    {

        var activity = Recurring(ActivityRecurrence.Weekly);

        var first = activity.BuildNextOccurrence()!;
        var second = activity.BuildNextOccurrence()!;

        Assert.Equal(first.SeriesId, second.SeriesId);
        Assert.Equal(first.SeriesSequence, second.SeriesSequence);
        Assert.Equal(first.DueAt, second.DueAt);
        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Ligar_recorrencia_depois_ancora_a_serie_na_propria_atividade()
    {
        var activity = Activity.Create(new ActivityDraft(
            ActivityType.Call, "Vira recorrente", DueAt: Due, CompanyId: Company));

        Assert.Null(activity.SeriesId);

        activity.Update(new ActivityDraft(
            ActivityType.Call,
            "Vira recorrente",
            DueAt: Due,
            Recurrence: ActivityRecurrence.Monthly,
            CompanyId: Company));

        Assert.Equal(activity.Id, activity.SeriesId);
        Assert.Equal(1, activity.SeriesSequence);
    }
}
