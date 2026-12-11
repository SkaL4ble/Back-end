using API.Applications.Conversoes.ConversoesDeDto.ConversoesProjetoDto;
using API.Applications.Services.ProjetoService.ProjetoServices;
using API.Applications.Services.TecnologiaServices;
using API.Applications.Validacoes;
using API.Domains;
using API.DTOs.PaginanaoDto;
using API.DTOs.ProjetoDto;
using API.Exceptions;
using API.Interfaces.ProjetoInterfaces;

namespace API.Applications.Services.ProjetoServices;

public class ProjetoService
{
    private const int TamanhoMaximoLink = 150;
    private const int TamanhoMaximoLinkDocumentacao = 500;

    private readonly IProjetoRepository _repository;
    private readonly IProjetoSonarRepository _sonarRepository;
    private readonly TecnologiaService _service;
    private readonly ProjetoSonarService _sonarService;
    private readonly ValidacoesGerais _validacoes;

    public ProjetoService(IProjetoRepository repository, IProjetoSonarRepository sonarRepository, ProjetoSonarService sonarService, ValidacoesGerais validacoes, TecnologiaService service  )
    {
        _repository = repository;
        _sonarRepository = sonarRepository;
        _sonarService = sonarService;
        _validacoes = validacoes;
        _service = service;
    }

    // ================================ VALIDAÇÕES =================================

    private static string NormalizarLink(string? link)
    {
        if (string.IsNullOrWhiteSpace(link))
            throw new DomainException("O link do repositório é obrigatório");

        var linkNormalizado = link.Trim();
        if (linkNormalizado.Length > TamanhoMaximoLink)
            throw new DomainException($"O link do repositório deve ter no máximo {TamanhoMaximoLink} caracteres");

        return linkNormalizado;
    }

    public async Task<Projeto> BuscarOuFalharAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
            throw new DomainException("Projeto não encontrado");

        return await _repository.ObterPorIdAsync(id, cancellationToken)
            ?? throw new DomainException("Projeto não encontrado");
    }

    private async Task ValidarProjetoAsync(CriarProjetoDto dto, Guid? autorId, Guid? projetoId = null, CancellationToken cancellationToken = default)
    {
        if (dto is null)
            throw new DomainException("Informe os dados do projeto");

        dto.TecnologiasIds ??= new List<int>();
        dto.UsuariosId ??= new List<Guid?>();
        dto.Documentacoes ??= new List<string>();
        ValidarDocumentacoes(dto.Documentacoes);
        dto.Nome = _validacoes.NormalizarNome(dto.Nome);
        dto.LinkRepositorio = NormalizarLink(dto.LinkRepositorio);

        _validacoes.ValidarUsuario(autorId);
        _validacoes.ValidarStatusProjeto(dto.StatusId);
        _validacoes.ValidarTipoProjeto(dto.TipoId);

        if (await _repository.NomeProjetoExisteAsync(dto.Nome, projetoId, cancellationToken))
            throw new DomainException("Projeto já existe");

        if (dto.TecnologiasIds.Count > 0)
        {
            foreach (var tecnologiaId in dto.TecnologiasIds.Distinct())
            {
                _validacoes.ValidarTecnologia(tecnologiaId);
            }
        }

        if (dto.UsuariosId.Count > 0)
        {
            foreach (var usuarioId in dto.UsuariosId.Distinct())
            {
                if (usuarioId == Guid.Empty)
                    throw new DomainException("Um dos usuários informados não foi encontrado ou está inativo");
                _validacoes.ValidarUsuario(usuarioId);
            }
        }
    }

    private static void ValidarDocumentacoes(IEnumerable<string> documentacoes)
    {
        foreach (var linkDocumentacao in documentacoes)
        {
            if (string.IsNullOrWhiteSpace(linkDocumentacao))
                throw new DomainException("O link da documentação é obrigatório");

            var linkNormalizado = linkDocumentacao.Trim();
            if (linkNormalizado.Length > TamanhoMaximoLinkDocumentacao ||
                !Uri.TryCreate(linkNormalizado, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new DomainException("Informe um link de documentação válido");
            }
        }
    }

    private void ValidarFiltro(FiltroProjetoDto filtro)
    {
        filtro ??= new FiltroProjetoDto();
        if (filtro.UsuarioId.HasValue) _validacoes.ValidarUsuario(filtro.UsuarioId);
        if (filtro.StatusId.HasValue) _validacoes.ValidarStatusProjeto(filtro.StatusId);
        if (filtro.TipoId.HasValue) _validacoes.ValidarTipoProjeto(filtro.TipoId);
    }

    // ================================ CRUD =================================
    public async Task<ListarProjetoDto> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var projeto = await BuscarOuFalharAsync(id, cancellationToken);
        await _service.SincronizarProjetoAsync(id);
        return ConversaoProjeto.ConverterParaDto(projeto);
    }

    public async Task<ListarProjetoDto> AdicionarProjetoAsync(CriarProjetoDto dto, Guid autorId, CancellationToken cancellationToken = default)
    {
        if (dto is null)
            throw new DomainException("Informe os dados do projeto");

        if (autorId == Guid.Empty)
            throw new DomainException("Usuario nao autenticado");

        await ValidarProjetoAsync(dto, autorId, null, cancellationToken);
        var projetoId = Guid.NewGuid();

        if (await _repository.LinkRepositorioExisteAsync(dto.LinkRepositorio!, null, cancellationToken))
            throw new DomainException("Link de repositório já existe");

        var projeto = ConversaoProjeto.ConverterParaDomain(dto, projetoId, autorId);

        await _repository.CadastrarProjetoAsync(projeto, cancellationToken);

        await _sonarService.CriarProjetoSonarJuntoAProjetoAsync(projeto, dto.WorkflowId, cancellationToken);

        return await ObterPorIdAsync(projetoId, cancellationToken);
    }

    public async Task AtualizarAsync(Guid id, CriarProjetoDto dto, Guid autorId, CancellationToken cancellationToken = default)
    {
        _ = await BuscarOuFalharAsync(id, cancellationToken);
        await ValidarProjetoAsync(dto, autorId, id, cancellationToken);
        await _repository.AtualizarProjetoAsync(id, ConversaoProjeto.ConverterParaDomain(dto, id, autorId), cancellationToken);
    }

    public async Task RemoverAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _ = await BuscarOuFalharAsync(id, cancellationToken);
        await _repository.DeletarProjetoAsync(id, cancellationToken);
    }

    // ================================ LISTAGEM =================================
    public async Task<RespostaPaginadaDto<ListarProjetoDto>> ListarProjetosAsync(FiltroProjetoDto filtro, CancellationToken cancellationToken = default)
    {
        filtro ??= new FiltroProjetoDto();
        ValidarFiltro(filtro);
        var pagina = await _repository.ListarProjetosAsync(filtro, cancellationToken);
        return new RespostaPaginadaDto<ListarProjetoDto>
        {
            Items = pagina.Items.Select(ConversaoProjeto.ConverterParaDto).ToList(),
            Page = pagina.Page,
            PageSize = pagina.PageSize,
            TotalItems = pagina.TotalItems,
            TotalPages = pagina.TotalPages
        };
    }

    public async Task<RespostaPaginadaDto<ListarProjetoDto>> ListarProjetosDoUsuarioAsync(Guid usuarioId, FiltroProjetoDto filtro, CancellationToken cancellationToken = default)
    {
        filtro ??= new FiltroProjetoDto();
        ValidarFiltro(filtro);
        var pagina = await _repository.ListarProjetosDoUsuarioAsync(usuarioId, filtro, cancellationToken);
        return new RespostaPaginadaDto<ListarProjetoDto>
        {
            Items = pagina.Items.Select(ConversaoProjeto.ConverterParaDto).ToList(),
            Page = pagina.Page,
            PageSize = pagina.PageSize,
            TotalItems = pagina.TotalItems,
            TotalPages = pagina.TotalPages
        };
    }

    public async Task<List<ListarProjetoDto>> ListarProjetosForaDoPrazoAsync(FiltroProjetoDto filtro, CancellationToken cancellationToken = default)
    {
        filtro ??= new FiltroProjetoDto();
        ValidarFiltro(filtro);
        var projetos = await _repository.ListarProjetosForaDoPrazoAsync(filtro, cancellationToken);
        return projetos
            .Select(ConversaoProjeto.ConverterParaDto)
            .ToList();
    }

    public async Task<List<ListarProjetoDto>> ListarProjetosDentroDoPrazoAsync(FiltroProjetoDto filtro, CancellationToken cancellationToken = default)
    {
        filtro ??= new FiltroProjetoDto();
        ValidarFiltro(filtro);
        var projetos = await _repository.ListarProjetosDentroDoPrazoAsync(filtro, cancellationToken);
        return projetos
            .Select(ConversaoProjeto.ConverterParaDto)
            .ToList();
    }

    // ================================ FUNCOES =================================
    public async Task<string> ObterLinkRepositorioPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var projeto = await BuscarOuFalharAsync(id, cancellationToken);
        return projeto.LinkRepositorio;
    }

    public async Task AssociarUsuarioAoProjetoAsync(Guid projetoId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        _ = await BuscarOuFalharAsync(projetoId, cancellationToken);

        _validacoes.ValidarUsuario(usuarioId);

        if (await _repository.UsuarioEstaAssociadoAoProjetoAsync(usuarioId, projetoId, cancellationToken))
            throw new DomainException("Usuário já associado ao projeto");

        await _repository.AssociarUsuarioAoProjetoAsync(usuarioId, projetoId, cancellationToken);
    }

    public async Task DesassociarUsuarioDoProjetoAsync(Guid projetoId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        _ = await BuscarOuFalharAsync(projetoId, cancellationToken);

        if (!await _repository.UsuarioEstaAssociadoAoProjetoAsync(usuarioId, projetoId, cancellationToken))
            throw new DomainException("Usuário não associado ao projeto");

        await _repository.DesassociarUsuarioDoProjetoAsync(usuarioId, projetoId, cancellationToken);
    }
}
