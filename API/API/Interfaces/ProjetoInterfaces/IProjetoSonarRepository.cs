using API.Domains;

namespace API.Interfaces.ProjetoInterfaces;

public interface IProjetoSonarRepository
{
    Task<ProjetoSonar?> ObterPorIdAsync(Guid projetoSonarId, CancellationToken cancellationToken = default);
    Task<string?> ObterChaveSonarPorProjetoAsync(Guid projetoId, CancellationToken cancellationToken = default);
    Task<List<Workflow>> ObterWorkflowsAsync(CancellationToken cancellationToken = default);
    Task<bool> WorkflowExisteAsync(int workflowId, CancellationToken cancellationToken = default);
    Task<bool> ProjetoExisteAsync(Guid projetoId, CancellationToken cancellationToken = default);
    Task AdicionarAsync(ProjetoSonar projetoSonar, CancellationToken cancellationToken = default);
    Task AtualizarAsync(ProjetoSonar projetoSonar, CancellationToken cancellationToken = default);
    Task<List<Guid>> ListarIdsPorUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    Task<List<string>> ListarChavesSonarPorProjetoAsync(Guid projetoId, CancellationToken cancellationToken = default);
}