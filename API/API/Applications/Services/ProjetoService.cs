using API.Applications.Conversoes.ConversoesDeDto;
using API.Applications.Validacoes;
using API.Domains;
using API.DTOs.ProjetoDto;
using API.Exceptions;
using API.Interfaces;

namespace API.Applications.Services;

public class ProjetoService
{
    private const int TamanhoMaximoLink = 150;

    private readonly IProjetoRepository _repository;
    private readonly IProjetoSonarRepository _sonarRepository;
    private readonly ProjetoSonarService _sonarService;
    private readonly ValidacoesGerais _validacoes;

    public ProjetoService(IProjetoRepository repository, IProjetoSonarRepository sonarRepository, ProjetoSonarService sonarService, ValidacoesGerais validacoes)
    {
        _repository = repository;
        _sonarRepository = sonarRepository;
        _sonarService = sonarService;
        _validacoes = validacoes;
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

    public Projeto BuscarOuFalhar(Guid id)
    {
        if (id == Guid.Empty)
            throw new DomainException("Projeto não encontrado");

        return _repository.ObterPorId(id)
            ?? throw new DomainException("Projeto não encontrado");
    }

    private void ValidarProjeto(CriarProjetoDto dto, Guid? autorId, Guid? projetoId = null)
    {
        if (dto is null)
            throw new DomainException("Informe os dados do projeto");
        dto.Nome = _validacoes.NormalizarNome(dto.Nome);
        dto.LinkRepositorio = NormalizarLink(dto.LinkRepositorio);

        _validacoes.ValidarUsuario(autorId);
        _validacoes.ValidarStatusProjeto(dto.StatusId);
        _validacoes.ValidarTipoProjeto(dto.TipoId);

        if (_repository.NomeProjetoExiste(dto.Nome, projetoId))
            throw new DomainException("Projeto já existe");

        if (dto.TecnologiasIds.Count() > 0)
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

    private void ValidarFiltro(FiltroProjetoDto filtro)
    {
        filtro ??= new FiltroProjetoDto();
        if (filtro.UsuarioId.HasValue) _validacoes.ValidarUsuario(filtro.UsuarioId);
        if (filtro.StatusId.HasValue) _validacoes.ValidarStatusProjeto(filtro.StatusId);
        if (filtro.TipoId.HasValue) _validacoes.ValidarTipoProjeto(filtro.TipoId);
    }

    // ================================ CRUD =================================
    public ListarProjetoDto ObterPorId(Guid id)
    {
        return ConversaoProjeto.ConverterParaDto(BuscarOuFalhar(id));
    }

    public async Task AdicionarProjeto(CriarProjetoDto dto, Guid autorId)
    {
        if (dto is null)
            throw new DomainException("Informe os dados do projeto");

        if(autorId == Guid.Empty)
            throw new DomainException("Usuario nao autenticado");

        //ValidarProjeto(dto, autorId);
        var projetoId = Guid.NewGuid();

        if (dto.LinkRepositorio != null && _repository.LinkRepositorioExiste(dto.LinkRepositorio, projetoId))
            throw new DomainException("Link de repositório já existe");
        _repository.CadastrarProjeto(ConversaoProjeto.ConverterParaDomain(dto, projetoId, autorId));

        if(dto.UsuariosId.Count > 0)
            _repository.AtualizarColaboradores(projetoId, dto.UsuariosId);

        await _sonarService.CriarProjetoSonarJuntoAProjeto(ConversaoProjeto.ConverterParaDomain(dto, projetoId, autorId), dto.WorkflowId);

    }

    public void Atualizar(Guid id, CriarProjetoDto dto, Guid autorId)
    {
        _ = BuscarOuFalhar(id);
        ValidarProjeto(dto, id);
        _repository.AtualizarProjeto(id, ConversaoProjeto.ConverterParaDomain(dto, autorId, id));
        _repository.AtualizarColaboradores(id, dto.UsuariosId);
    }

    public void Remover(Guid id)
    {
        _ = BuscarOuFalhar(id);
        _repository.DeletarProjeto(id);
    }

    // ================================ LISTAGEM =================================
    public List<ListarProjetoDto> ListarProjetos(FiltroProjetoDto filtro)
    {
        filtro ??= new FiltroProjetoDto();
        ValidarFiltro(filtro);
        return _repository.ListarProjetos(filtro)
            .Select(ConversaoProjeto.ConverterParaDto)
            .ToList();
    }

    public List<ListarProjetoDto> ListarProjetosForaDoPrazo(FiltroProjetoDto filtro)
    {
        filtro ??= new FiltroProjetoDto();
        ValidarFiltro(filtro);
        return _repository.ListarProjetosForaDoPrazo(filtro)
            .Select(ConversaoProjeto.ConverterParaDto)
            .ToList();
    }

    public List<ListarProjetoDto> ListarProjetosDentroDoPrazo(FiltroProjetoDto filtro)
    {
        filtro ??= new FiltroProjetoDto();
        ValidarFiltro(filtro);
        return _repository.ListarProjetosDentroDoPrazo(filtro)
            .Select(ConversaoProjeto.ConverterParaDto)
            .ToList();
    }

    // ================================ FUNCOES =================================
    public string ObterLinkRepositorioPorId(Guid id)
    {
        return BuscarOuFalhar(id).LinkRepositorio;
    }

    public void AssociarUsuarioAoProjeto(Guid projetoId, Guid usuarioId)
    {
        _ = BuscarOuFalhar(projetoId);

        _validacoes.ValidarUsuario(usuarioId);

        if (_repository.UsuarioEstaAssociadoAoProjeto(usuarioId, projetoId))
            throw new DomainException("Usuário já associado ao projeto");

        _repository.AssociarUsuarioAoProjeto(usuarioId, projetoId);
    }

    public void DesassociarUsuarioDoProjeto(Guid projetoId, Guid usuarioId)
    {
        _ = BuscarOuFalhar(projetoId);

        if (!_repository.UsuarioEstaAssociadoAoProjeto(usuarioId, projetoId))
            throw new DomainException("Usuário não associado ao projeto");

        _repository.DesassociarUsuarioDoProjeto(usuarioId, projetoId);
    }
}
