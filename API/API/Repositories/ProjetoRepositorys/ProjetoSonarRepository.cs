using API.Contexts;
using API.Domains;
using API.Interfaces.ProjetoInterfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Repositories.ProjetoRepositorys;

public class ProjetoSonarRepository : IProjetoSonarRepository
{
    private readonly SkaL4bleContext _context;

    public ProjetoSonarRepository(SkaL4bleContext context)
    {
        _context = context;
    }

    public async Task<ProjetoSonar?> ObterPorIdAsync(Guid projetoSonarId, CancellationToken cancellationToken = default) =>
        await _context.ProjetoSonar.FirstOrDefaultAsync(p => p.ProjetoSonarId == projetoSonarId, cancellationToken);

    public async Task<string?> ObterChaveSonarPorProjetoAsync(Guid projetoId, CancellationToken cancellationToken = default)
    {
        return await _context.ProjetoSonar
            .Where(projetoSonar => projetoSonar.ProjetoId == projetoId)
            .Select(projetoSonar => projetoSonar.ChaveSonar)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> WorkflowExisteAsync(int workflowId, CancellationToken cancellationToken = default) =>
        await _context.Workflow.AnyAsync(w => w.WorkflowId == workflowId, cancellationToken);

    public async Task<List<Workflow>> ObterWorkflowsAsync(CancellationToken cancellationToken = default) =>
        await _context.Workflow.ToListAsync(cancellationToken);

    public async Task<bool> ProjetoExisteAsync(Guid projetoId, CancellationToken cancellationToken = default) =>
        await _context.Projeto.AnyAsync(p => p.ProjetoId == projetoId && p.Ativo, cancellationToken);

    public async Task AdicionarAsync(ProjetoSonar projetoSonar, CancellationToken cancellationToken = default)
    {
        await _context.ProjetoSonar.AddAsync(projetoSonar, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AtualizarAsync(ProjetoSonar projetoSonar, CancellationToken cancellationToken = default)
    {
        _context.ProjetoSonar.Update(projetoSonar);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<Guid>> ListarIdsPorUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        return await _context.Projeto
            .Where(projeto =>
                projeto.Ativo &&
                projeto.Usuario.Any(usuario => usuario.UsuarioId == usuarioId))
            .Select(projeto => projeto.ProjetoId)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<string>> ListarChavesSonarPorProjetoAsync(Guid projetoId, CancellationToken cancellationToken = default)
    {
        return await _context.ProjetoSonar
            .Where(projetoSonar => projetoSonar.ProjetoId == projetoId)
            .Select(projetoSonar => projetoSonar.ChaveSonar)
            .Where(chave => !string.IsNullOrWhiteSpace(chave))
            .ToListAsync(cancellationToken);
    }
}