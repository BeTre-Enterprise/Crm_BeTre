using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Tests.Activities;

public sealed class ActivityLifecycleTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly Guid Actor = Guid.NewGuid();

    private static ActivityDraft CallDraft(
        DateTime? dueAt = null,
        ActivityRecurrence recurrence = ActivityRecurrence.None,
        int interval = 1,
        DateTime? until = null)
    {
        return new ActivityDraft(
            ActivityType.Call,
            "Retomar proposta",
            DueAt: dueAt ?? new DateTime(2026, 3, 10, 14, 0, 0, DateTimeKind.Utc),
            Recurrence: recurrence,
            RecurrenceInterval: interval,
            RecurrenceUntil: until,
            CompanyId: Company);
    }

    [Fact]
    public void Todos_os_tipos_do_requisito_sao_representaveis()
    {
        ActivityType[] required =
        [
            ActivityType.Task,
            ActivityType.Call,
            ActivityType.WhatsApp,
            ActivityType.Email,
            ActivityType.Meeting,
            ActivityType.FollowUp,
            ActivityType.Reminder,
            ActivityType.Appointment
        ];

        foreach (var type in required)
        {
            var draft = new ActivityDraft(
                type,
                $"Item {type}",
                DueAt: new DateTime(2026, 3, 10, 14, 0, 0, DateTimeKind.Utc),
                CompanyId: Company);

            Assert.Equal(type, Activity.Create(draft).Type);
        }
    }

    [Fact]
    public void Rotulo_livre_nao_desloca_o_tipo()
    {

        var activity = Activity.Create(CallDraft() with { CustomLabel = "  Cold call  " });

        Assert.Equal("Cold call", activity.CustomLabel);
        Assert.Equal(ActivityType.Call, activity.Type);
    }

    [Fact]
    public void Interacao_sem_nenhum_vinculo_e_recusada()
    {
        var draft = new ActivityDraft(
            ActivityType.Call,
            "Ligação solta",
            DueAt: new DateTime(2026, 3, 10, 14, 0, 0, DateTimeKind.Utc));

        var error = Assert.Throws<DomainException>(() => Activity.Create(draft));
        Assert.Contains("vínculo", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(ActivityType.Task)]
    [InlineData(ActivityType.Reminder)]
    [InlineData(ActivityType.Appointment)]
    public void Item_pessoal_vive_sem_vinculo(ActivityType type)
    {

        var draft = new ActivityDraft(
            type,
            "Revisar pipeline",
            DueAt: new DateTime(2026, 3, 10, 14, 0, 0, DateTimeKind.Utc));

        Assert.Null(Activity.Create(draft).CompanyId);
    }

    [Fact]
    public void Concluir_registra_ator_momento_e_desfecho()
    {
        var activity = Activity.Create(CallDraft());
        var at = new DateTime(2026, 3, 10, 17, 30, 0, DateTimeKind.Utc);

        activity.Complete(at, Actor, ActivityOutcome.NoAnswer, "  Caixa postal nas duas tentativas.  ");

        Assert.Equal(ActivityStatus.Done, activity.Status);
        Assert.Equal(at, activity.CompletedAt);
        Assert.Equal(Actor, activity.CompletedByUserId);
        Assert.Equal(ActivityOutcome.NoAnswer, activity.Outcome);
        Assert.Equal("Caixa postal nas duas tentativas.", activity.OutcomeNotes);
    }

    [Fact]
    public void Atividade_em_andamento_ainda_pode_ser_concluida()
    {
        var activity = Activity.Create(CallDraft());
        activity.Start();

        Assert.Equal(ActivityStatus.InProgress, activity.Status);
        Assert.True(activity.IsOpen);

        activity.Complete(DateTime.UtcNow, Actor, ActivityOutcome.Successful, null);
        Assert.Equal(ActivityStatus.Done, activity.Status);
    }

    [Fact]
    public void Concluida_nao_conclui_de_novo_nem_cancela()
    {
        var activity = Activity.Create(CallDraft());
        activity.Complete(DateTime.UtcNow, Actor, ActivityOutcome.Successful, null);

        Assert.Throws<DomainException>(() =>
            activity.Complete(DateTime.UtcNow, Actor, ActivityOutcome.Successful, null));
        Assert.Throws<DomainException>(() => activity.Cancel(DateTime.UtcNow, "mudou de ideia"));
        Assert.Throws<DomainException>(() => activity.Start());
    }

    [Fact]
    public void Cancelar_nao_e_concluir()
    {

        var activity = Activity.Create(CallDraft());
        var at = new DateTime(2026, 3, 9, 12, 0, 0, DateTimeKind.Utc);

        activity.Cancel(at, "Cliente adiou o projeto.");

        Assert.Equal(ActivityStatus.Cancelled, activity.Status);
        Assert.Equal(at, activity.CancelledAt);
        Assert.Equal("Cliente adiou o projeto.", activity.CancellationReason);
        Assert.Null(activity.CompletedAt);
        Assert.Null(activity.Outcome);
        Assert.False(activity.IsOpen);
    }

    [Fact]
    public void Atividade_encerrada_nao_e_editada()
    {
        var activity = Activity.Create(CallDraft());
        activity.Cancel(DateTime.UtcNow, null);

        Assert.Throws<DomainException>(() => activity.Update(CallDraft() with { Subject = "Outro assunto" }));
    }

    [Fact]
    public void Fusao_alcanca_atividade_ja_concluida()
    {

        var activity = Activity.Create(CallDraft());
        activity.Complete(DateTime.UtcNow, Actor, ActivityOutcome.Successful, null);

        var winner = Guid.NewGuid();
        activity.ReassignLinks(winner, null, null, null);

        Assert.Equal(winner, activity.CompanyId);
        Assert.Equal(ActivityStatus.Done, activity.Status);
    }

    [Fact]
    public void Fim_anterior_ao_inicio_e_recusado()
    {
        var start = new DateTime(2026, 3, 10, 14, 0, 0, DateTimeKind.Utc);
        var draft = CallDraft() with { StartAt = start, EndAt = start.AddHours(-1) };

        Assert.Throws<DomainException>(() => Activity.Create(draft));
    }

    [Fact]
    public void Datas_sem_kind_sao_tratadas_como_utc()
    {
        var draft = CallDraft() with { StartAt = new DateTime(2026, 3, 10, 14, 0, 0) };
        var activity = Activity.Create(draft);

        Assert.Equal(DateTimeKind.Utc, activity.StartAt!.Value.Kind);
    }

    [Fact]
    public void Fuso_do_combinado_e_guardado_separado_do_instante()
    {

        var activity = Activity.Create(CallDraft() with
        {
            TimeZoneId = "Europe/Lisbon",
            StartAt = new DateTime(2026, 3, 3, 9, 0, 0, DateTimeKind.Utc)
        });

        Assert.Equal("Europe/Lisbon", activity.TimeZoneId);
        Assert.Equal(new DateTime(2026, 3, 3, 9, 0, 0, DateTimeKind.Utc), activity.StartAt);
    }

    [Fact]
    public void Anonimizacao_alcanca_o_texto_do_desfecho()
    {

        var activity = Activity.Create(CallDraft() with { CustomLabel = "Cold call" });
        activity.Complete(DateTime.UtcNow, Actor, ActivityOutcome.Declined, "Falei com o Allan, telefone 11 99999-0000.");

        activity.AnonymizeText();

        Assert.Equal("[anonimizado]", activity.Subject);
        Assert.Null(activity.OutcomeNotes);
        Assert.Null(activity.CustomLabel);

        Assert.Equal(ActivityOutcome.Declined, activity.Outcome);
    }
}
