using API.Domains;

namespace API.Interfaces.ProjetoInterfaces;

public interface IDocumentacaoProjetoRepository
{
    Task<List<DocumentacaoProjeto>> ListarDocumentacaoPorProjeto(
        Guid projetoId, CancellationToken cancellationToken = default);
    Task<DocumentacaoProjeto?> ObterPorId(
        int documentacaoId, CancellationToken cancellationToken = default);
    Task Adicionar(
        DocumentacaoProjeto documentacao, CancellationToken cancellationToken = default);
    Task<bool> Remover(
        int documentacaoId, Guid projetoId, CancellationToken cancellationToken = default);
}
