using API.Domains;
using API.DTOs.DocumentacaoDto;
using API.Exceptions;
using API.Interfaces.ProjetoInterfaces;

namespace API.Applications.Services.ProjetoServices;

public class DocumentacaoService
{
    private readonly IDocumentacaoProjetoRepository _repository;
    private readonly IProjetoRepository _projetoRepository;

    public DocumentacaoService(
        IDocumentacaoProjetoRepository repository,
        IProjetoRepository projetoRepository)
    {
        _repository = repository;
        _projetoRepository = projetoRepository;
    }

    public async Task<List<ListarDocumentacaoDto>> ListarPorProjetoAsync(
        Guid projetoId,
        CancellationToken cancellationToken = default)
    {
        await ValidarProjetoAsync(projetoId, cancellationToken);

        var documentacoes = await _repository.ListarDocumentacaoPorProjeto(
            projetoId,
            cancellationToken);

        return documentacoes.Select(ConverterParaDto).ToList();
    }

    public async Task<ListarDocumentacaoDto> AdicionarAsync(
        Guid projetoId,
        CriarDocumentacaoDto dto,
        CancellationToken cancellationToken = default)
    {
        await ValidarProjetoAsync(projetoId, cancellationToken);

        if (dto is null || string.IsNullOrWhiteSpace(dto.LinkDocumentacao))
            throw new DomainException("O link da documentação é obrigatório");

        var link = dto.LinkDocumentacao.Trim();
        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new DomainException("Informe um link de documentação válido");
        }

        var documentacao = new DocumentacaoProjeto
        {
            ProjetoId = projetoId,
            LinkDocumentacao = link
        };

        await _repository.Adicionar(documentacao, cancellationToken);
        return ConverterParaDto(documentacao);
    }

    public async Task RemoverAsync(
        Guid projetoId,
        int documentacaoId,
        CancellationToken cancellationToken = default)
    {
        await ValidarProjetoAsync(projetoId, cancellationToken);

        var removido = await _repository.Remover(
            documentacaoId,
            projetoId,
            cancellationToken);

        if (!removido)
            throw new DomainException("Documentação não encontrada para este projeto");
    }

    private async Task ValidarProjetoAsync(
        Guid projetoId,
        CancellationToken cancellationToken)
    {
        if (projetoId == Guid.Empty ||
            await _projetoRepository.ObterPorIdAsync(projetoId, cancellationToken) is null)
        {
            throw new DomainException("Projeto não encontrado");
        }
    }

    private static ListarDocumentacaoDto ConverterParaDto(
        DocumentacaoProjeto documentacao) => new()
        {
            DocumentacaoId = documentacao.DocumentacaoId,
            ProjetoId = documentacao.ProjetoId,
            Documentacao = documentacao.LinkDocumentacao
        };
}
