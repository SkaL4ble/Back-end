using API.Contexts;
using API.Domains;
using API.Interfaces.ProjetoInterfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Repositories.ProjetoRepositorys;

public class DocumentacaoProjetoRepository : IDocumentacaoProjetoRepository
{
    private readonly SkaL4bleContext _context;

    public DocumentacaoProjetoRepository(SkaL4bleContext context)
    {
        _context = context;
    }

    public Task<List<DocumentacaoProjeto>> ListarDocumentacaoPorProjeto(
        Guid projetoId, CancellationToken cancellationToken = default)
    {
        return _context.DocumentacaoProjeto
            .AsNoTracking()
            .Where(d => d.ProjetoId == projetoId)
            .OrderBy(d => d.LinkDocumentacao)
            .ToListAsync(cancellationToken);
    }

    public Task<DocumentacaoProjeto?> ObterPorId(
        int documentacaoId, CancellationToken cancellationToken = default)
    {
        return _context.DocumentacaoProjeto
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.DocumentacaoId == documentacaoId, cancellationToken);
    }

    public async Task Adicionar(
        DocumentacaoProjeto documentacao, CancellationToken cancellationToken = default)
    {
        await _context.DocumentacaoProjeto.AddAsync(documentacao, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> Remover(
        int documentacaoId, Guid projetoId, CancellationToken cancellationToken = default)
    {
        var documentacao = await _context.DocumentacaoProjeto
            .FirstOrDefaultAsync(d => d.DocumentacaoId == documentacaoId && d.ProjetoId == projetoId, cancellationToken);

        if (documentacao is null)
            return false;

        _context.DocumentacaoProjeto.Remove(documentacao);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
