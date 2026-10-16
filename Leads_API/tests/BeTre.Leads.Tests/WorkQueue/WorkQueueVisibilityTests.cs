using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Modules.WorkQueue;
using BeTre.Leads.Application.Modules.WorkQueue.Dtos;
using BeTre.Leads.Application.Modules.WorkQueue.Interfaces;

namespace BeTre.Leads.Tests.WorkQueue;

public sealed class WorkQueueVisibilityTests
{
    private sealed class RecordingRepository : IWorkQueueRepository
    {
        public WorkQueueSources? Requested { get; private set; }
        public bool WasCalled { get; private set; }

        public Task<IReadOnlyList<WorkQueueItemDto>> CollectAsync(
            Guid ownerId,
            WorkQueueSources sources,
            WorkQueueWindow window,
            CancellationToken ct)
        {
            WasCalled = true;
            Requested = sources;
            return Task.FromResult<IReadOnlyList<WorkQueueItemDto>>([]);
        }
    }

    private static async Task<WorkQueueSources?> SourcesForAsync(params string[] roles)
    {
        var repository = new RecordingRepository();
        var service = new WorkQueueService(repository);

        await service.GetAsync(Guid.NewGuid(), roles, new WorkQueueRequest(), CancellationToken.None);
        return repository.Requested;
    }

    [Fact]
    public async Task Papel_comercial_puxa_as_quatro_fontes()
    {
        var sources = await SourcesForAsync(AuthRoles.Comercial);

        Assert.NotNull(sources);
        Assert.True(sources!.Activities);
        Assert.True(sources.Leads);
        Assert.True(sources.Opportunities);
        Assert.True(sources.Proposals);
    }

    [Fact]
    public async Task Papel_desconhecido_nao_le_fonte_nenhuma()
    {

        var repository = new RecordingRepository();
        var service = new WorkQueueService(repository);

        var response = await service.GetAsync(
            Guid.NewGuid(),
            ["PapelQueNaoExiste"],
            new WorkQueueRequest(),
            CancellationToken.None);

        Assert.False(repository.WasCalled);
        Assert.Empty(response.Items);
        Assert.Equal(0, response.Total);
    }

    [Fact]
    public async Task Sem_papel_nenhum_a_fila_nao_consulta_o_banco()
    {
        var repository = new RecordingRepository();
        var service = new WorkQueueService(repository);

        await service.GetAsync(Guid.NewGuid(), [], new WorkQueueRequest(), CancellationToken.None);

        Assert.False(repository.WasCalled);
    }

    [Fact]
    public async Task Owner_vazio_e_recusado_antes_de_qualquer_consulta()
    {
        var repository = new RecordingRepository();
        var service = new WorkQueueService(repository);

        await Assert.ThrowsAsync<ArgumentException>(() => service.GetAsync(
            Guid.Empty,
            [AuthRoles.Admin],
            new WorkQueueRequest(),
            CancellationToken.None));

        Assert.False(repository.WasCalled);
    }

    [Fact]
    public async Task Contagem_por_tipo_ignora_o_filtro_de_tipo()
    {

        var service = new WorkQueueService(new StubRepository(
        [
            Item("activity:1", WorkQueueItemType.OverdueActivity, WorkQueueSeverity.High),
            Item("activity:2", WorkQueueItemType.OverdueActivity, WorkQueueSeverity.High),
            Item("proposal:1", WorkQueueItemType.ExpiredProposal, WorkQueueSeverity.Critical)
        ]));

        var response = await service.GetAsync(
            Guid.NewGuid(),
            [AuthRoles.Admin],
            new WorkQueueRequest(type: WorkQueueItemType.OverdueActivity),
            CancellationToken.None);

        Assert.Equal(2, response.Total);
        Assert.All(response.Items, x => Assert.Equal(WorkQueueItemType.OverdueActivity, x.Type));

        Assert.Equal(2, response.CountsByType.Single(x => x.type == WorkQueueItemType.OverdueActivity).count);
        Assert.Equal(1, response.CountsByType.Single(x => x.type == WorkQueueItemType.ExpiredProposal).count);
    }

    [Fact]
    public async Task Filtro_de_severidade_minima_corta_o_ruido_sem_apagar_a_contagem()
    {
        var service = new WorkQueueService(new StubRepository(
        [
            Item("opportunity:1", WorkQueueItemType.OpportunityWithoutNextStep, WorkQueueSeverity.Medium),
            Item("proposal:1", WorkQueueItemType.ExpiredProposal, WorkQueueSeverity.Critical)
        ]));

        var response = await service.GetAsync(
            Guid.NewGuid(),
            [AuthRoles.Admin],
            new WorkQueueRequest(minSeverity: WorkQueueSeverity.High),
            CancellationToken.None);

        Assert.Single(response.Items);
        Assert.Equal("proposal:1", response.Items[0].Id);
        Assert.Equal(2, response.CountsByType.Sum(x => x.count));
    }

    [Fact]
    public async Task Fonte_no_teto_e_anunciada_em_vez_de_silenciada()
    {

        var flood = Enumerable.Range(0, WorkQueueRanking.MaxItemsPerSource)
            .Select(i => Item($"activity:{i:D4}", WorkQueueItemType.OverdueActivity, WorkQueueSeverity.High))
            .ToList();

        var service = new WorkQueueService(new StubRepository(flood));

        var response = await service.GetAsync(
            Guid.NewGuid(),
            [AuthRoles.Admin],
            new WorkQueueRequest(),
            CancellationToken.None);

        Assert.True(response.IsTruncated);
    }

    [Fact]
    public async Task Fila_curta_nao_se_declara_truncada()
    {
        var service = new WorkQueueService(new StubRepository(
        [
            Item("activity:1", WorkQueueItemType.OverdueActivity, WorkQueueSeverity.High)
        ]));

        var response = await service.GetAsync(
            Guid.NewGuid(),
            [AuthRoles.Admin],
            new WorkQueueRequest(),
            CancellationToken.None);

        Assert.False(response.IsTruncated);
    }

    private sealed class StubRepository : IWorkQueueRepository
    {
        private readonly IReadOnlyList<WorkQueueItemDto> _items;

        public StubRepository(IReadOnlyList<WorkQueueItemDto> items) => _items = items;

        public Task<IReadOnlyList<WorkQueueItemDto>> CollectAsync(
            Guid ownerId,
            WorkQueueSources sources,
            WorkQueueWindow window,
            CancellationToken ct) => Task.FromResult(_items);
    }

    private static WorkQueueItemDto Item(string id, WorkQueueItemType type, WorkQueueSeverity severity)
    {
        return new WorkQueueItemDto(
            id,
            type,
            severity,
            WorkQueueRanking.Score(severity, 0),
            "motivo",
            "titulo",
            WorkQueueEntityKind.Activity,
            Guid.NewGuid(),
            "/app/activities/x");
    }
}
