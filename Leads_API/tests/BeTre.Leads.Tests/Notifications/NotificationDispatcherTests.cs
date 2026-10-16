using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Notifications;
using BeTre.Leads.Application.Modules.Notifications.Dtos;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Domain.Notifications;

namespace BeTre.Leads.Tests.Notifications;

public sealed class NotificationDispatcherTests
{
    private sealed class FakeRepository : INotificationRepository
    {
        private readonly Dictionary<(Guid, NotificationCategory), bool> _preferences = new();

        public List<Notification> Created { get; } = [];

        public void Disable(Guid userId, NotificationCategory category) => _preferences[(userId, category)] = false;

        public Task AddAsync(Notification notification, CancellationToken ct)
        {
            Created.Add(notification);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsByDedupeKeyAsync(Guid userId, string dedupeKey, CancellationToken ct) =>
            Task.FromResult(Created.Any(x => x.UserId == userId && x.DedupeKey == dedupeKey));

        public Task<bool> IsCategoryEnabledAsync(Guid userId, NotificationCategory category, CancellationToken ct) =>
            Task.FromResult(_preferences.TryGetValue((userId, category), out var enabled)
                ? enabled
                : NotificationCatalog.IsCategoryEnabledByDefault(category));

        public Task<int> ResolveAsync(
            string relatedEntityType,
            Guid relatedEntityId,
            IReadOnlyCollection<string> types,
            DateTime resolvedAtUtc,
            CancellationToken ct)
        {
            var affected = Created
                .Where(x => x.RelatedEntityType == relatedEntityType
                    && x.RelatedEntityId == relatedEntityId
                    && !x.IsResolved
                    && types.Contains(x.Type))
                .ToList();

            foreach (var notification in affected)
                notification.Resolve(resolvedAtUtc);

            return Task.FromResult(affected.Count);
        }

        public Task<PagedResult<NotificationDto>> SearchAsync(Guid userId, NotificationListRequest request, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<Notification?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct) =>
            Task.FromResult(Created.SingleOrDefault(x => x.Id == id));

        public Task<int> MarkAllReadAsync(Guid userId, DateTime readAtUtc, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<NotificationPreference>> GetPreferencesAsync(Guid userId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<NotificationPreference>>([]);

        public Task<NotificationPreference?> GetPreferenceAsync(Guid userId, NotificationCategory category, CancellationToken ct) =>
            Task.FromResult<NotificationPreference?>(null);

        public Task AddPreferenceAsync(NotificationPreference preference, CancellationToken ct) => Task.CompletedTask;
    }

    private static readonly Guid User = Guid.NewGuid();
    private static readonly Guid Activity = Guid.NewGuid();
    private static readonly DateTime Monday = new(2026, 3, 9, 10, 0, 0, DateTimeKind.Utc);

    private static NotificationDispatchRequest OverdueAt(DateTime at) => new(
        User,
        NotificationCatalog.ActivityOverdue,
        "Atividade atrasada",
        "A atividade esta atrasada.",
        Activity,
        OccurredAtUtc: at);

    [Fact]
    public async Task Mesma_causa_na_mesma_janela_nao_repete()
    {
        var repository = new FakeRepository();
        var dispatcher = new NotificationDispatcher(repository);

        Assert.NotNull(await dispatcher.DispatchAsync(OverdueAt(Monday), CancellationToken.None));

        Assert.Null(await dispatcher.DispatchAsync(OverdueAt(Monday.AddHours(3)), CancellationToken.None));
        Assert.Null(await dispatcher.DispatchAsync(OverdueAt(Monday.AddHours(11)), CancellationToken.None));

        Assert.Single(repository.Created);
    }

    [Fact]
    public async Task Mesma_causa_na_janela_seguinte_avisa_de_novo()
    {

        var repository = new FakeRepository();
        var dispatcher = new NotificationDispatcher(repository);

        Assert.NotNull(await dispatcher.DispatchAsync(OverdueAt(Monday), CancellationToken.None));
        Assert.NotNull(await dispatcher.DispatchAsync(OverdueAt(Monday.AddDays(1)), CancellationToken.None));

        Assert.Equal(2, repository.Created.Count);
    }

    [Fact]
    public async Task Fato_pontual_nunca_repete()
    {
        var repository = new FakeRepository();
        var dispatcher = new NotificationDispatcher(repository);

        var lead = Guid.NewGuid();
        NotificationDispatchRequest Assigned(DateTime at) => new(
            User, NotificationCatalog.LeadAssigned, "Lead atribuido", "Mensagem", lead,
            Discriminator: User.ToString(), OccurredAtUtc: at);

        Assert.NotNull(await dispatcher.DispatchAsync(Assigned(Monday), CancellationToken.None));

        Assert.Null(await dispatcher.DispatchAsync(Assigned(Monday.AddYears(1)), CancellationToken.None));
    }

    [Fact]
    public async Task Discriminante_separa_dois_fatos_sobre_o_mesmo_registro()
    {

        var repository = new FakeRepository();
        var dispatcher = new NotificationDispatcher(repository);
        var proposal = Guid.NewGuid();

        Assert.NotNull(await dispatcher.DispatchAsync(new NotificationDispatchRequest(
            User, NotificationCatalog.ProposalExpiring, "Vencendo", "Mensagem", proposal,
            OccurredAtUtc: Monday), CancellationToken.None));

        Assert.NotNull(await dispatcher.DispatchAsync(new NotificationDispatchRequest(
            User, NotificationCatalog.ProposalExpired, "Vencida", "Mensagem", proposal,
            OccurredAtUtc: Monday), CancellationToken.None));

        Assert.Equal(2, repository.Created.Count);
    }

    [Fact]
    public async Task Reatribuir_para_outra_pessoa_avisa_a_outra_pessoa()
    {
        var repository = new FakeRepository();
        var dispatcher = new NotificationDispatcher(repository);
        var lead = Guid.NewGuid();
        var second = Guid.NewGuid();

        await dispatcher.DispatchAsync(new NotificationDispatchRequest(
            User, NotificationCatalog.LeadAssigned, "Lead", "Mensagem", lead,
            Discriminator: User.ToString(), OccurredAtUtc: Monday), CancellationToken.None);

        await dispatcher.DispatchAsync(new NotificationDispatchRequest(
            second, NotificationCatalog.LeadAssigned, "Lead", "Mensagem", lead,
            Discriminator: second.ToString(), OccurredAtUtc: Monday), CancellationToken.None);

        Assert.Equal(2, repository.Created.Count);
        Assert.Equal([User, second], repository.Created.Select(x => x.UserId));
    }

    [Fact]
    public async Task Preferencia_desligada_impede_a_notificacao()
    {
        var repository = new FakeRepository();
        repository.Disable(User, NotificationCategory.Agenda);
        var dispatcher = new NotificationDispatcher(repository);

        Assert.Null(await dispatcher.DispatchAsync(OverdueAt(Monday), CancellationToken.None));
        Assert.Empty(repository.Created);
    }

    [Fact]
    public async Task Preferencia_nao_alcanca_alerta_obrigatorio()
    {

        var repository = new FakeRepository();
        repository.Disable(User, NotificationCategory.Security);
        var dispatcher = new NotificationDispatcher(repository);

        var dispatched = await dispatcher.DispatchAsync(new NotificationDispatchRequest(
            User,
            NotificationCatalog.SecuritySessionsRevoked,
            "Sessoes encerradas",
            "Mensagem",
            User,
            OccurredAtUtc: Monday), CancellationToken.None);

        Assert.NotNull(dispatched);
        Assert.Equal(NotificationSeverity.Critical, dispatched!.Severity);
    }

    [Fact]
    public async Task Sinal_de_funil_desligado_por_padrao_nao_chega_sem_pedido()
    {
        var repository = new FakeRepository();
        var dispatcher = new NotificationDispatcher(repository);

        Assert.Null(await dispatcher.DispatchAsync(new NotificationDispatchRequest(
            User, NotificationCatalog.OpportunityStalled, "Parado", "Mensagem", Guid.NewGuid(),
            OccurredAtUtc: Monday), CancellationToken.None));
    }

    [Fact]
    public async Task Notificacao_nasce_com_destino_categoria_severidade_e_prazo()
    {
        var repository = new FakeRepository();
        var dispatcher = new NotificationDispatcher(repository);

        var dispatched = (await dispatcher.DispatchAsync(OverdueAt(Monday), CancellationToken.None))!;

        Assert.Equal($"/app/activities/{Activity}", dispatched.ActionUrl);
        Assert.Equal(NotificationCategory.Agenda, dispatched.Category);
        Assert.Equal(NotificationSeverity.Warning, dispatched.Severity);
        Assert.Equal(Monday.AddDays(60), dispatched.ExpiresAt);
    }

    [Fact]
    public async Task Tipo_fora_do_catalogo_estoura_em_vez_de_sumir()
    {

        var dispatcher = new NotificationDispatcher(new FakeRepository());

        await Assert.ThrowsAsync<InvalidOperationException>(() => dispatcher.DispatchAsync(
            new NotificationDispatchRequest(User, "TipoInventado", "Titulo", "Mensagem", Activity),
            CancellationToken.None));
    }

    [Fact]
    public async Task Causa_encerrada_marca_resolvido_sem_apagar_o_registro()
    {
        var repository = new FakeRepository();
        var dispatcher = new NotificationDispatcher(repository);

        await dispatcher.DispatchAsync(OverdueAt(Monday), CancellationToken.None);

        var resolved = await dispatcher.ResolveAsync(
            "Activity", Activity, [NotificationCatalog.ActivityOverdue], CancellationToken.None);

        Assert.Equal(1, resolved);
        Assert.Single(repository.Created);
        Assert.True(repository.Created[0].IsResolved);

        Assert.False(repository.Created[0].IsRead);
    }

    [Fact]
    public async Task Usuario_ou_entidade_invalidos_nao_criam_aviso_orfao()
    {
        var repository = new FakeRepository();
        var dispatcher = new NotificationDispatcher(repository);

        Assert.Null(await dispatcher.DispatchAsync(
            new NotificationDispatchRequest(Guid.Empty, NotificationCatalog.ActivityOverdue, "T", "M", Activity),
            CancellationToken.None));

        Assert.Null(await dispatcher.DispatchAsync(
            new NotificationDispatchRequest(User, NotificationCatalog.ActivityOverdue, "T", "M", Guid.Empty),
            CancellationToken.None));

        Assert.Empty(repository.Created);
    }
}
