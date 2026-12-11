using API.Applications.Constantes;
using API.Applications.Conversoes.ConversoesDeDto.ConversoesUsuarioDto;
using API.Applications.Regras;
using API.Applications.Services.GameficacaoServices;
using API.Applications.Services.TecnologiaServices;
using API.Applications.Services.ValidacaoService;
using API.Applications.Validacoes;
using API.Domains;
using API.DTOs.AutenticacaoDto;
using API.DTOs.PaginanaoDto;
using API.DTOs.ProjetoDto;
using API.DTOs.UsuarioDto;
using API.Exceptions;
using API.Interfaces.UsuarioInterfaces;

namespace API.Applications.Services.UsuarioServices
{
    public class UsuarioService
    {
        private readonly IUsuarioRepository _repository;
        private readonly ITipoUsuarioRepository _tipoUsuarioRepository;
        private readonly AutenticacaoService _autenticacaoService;
        private readonly ValidacoesGerais _validacoes;
        private readonly GameficacaoService _gameficacaoService;
        private readonly TecnologiaService _tecnologiaService;

        public UsuarioService(
            IUsuarioRepository repository,
            ITipoUsuarioRepository tipoUsuarioRepository,
            AutenticacaoService autenticacaoService,
            ValidacoesGerais validacoes,
            GameficacaoService gameficacaoService,
            TecnologiaService tecnologiaService)
        {
            _repository = repository;
            _tipoUsuarioRepository = tipoUsuarioRepository;
            _autenticacaoService = autenticacaoService;
            _validacoes = validacoes;
            _gameficacaoService = gameficacaoService;
            _tecnologiaService = tecnologiaService;
        }

        private void ValidarAtuacao(List<int> atuacaoId)
        {
            foreach (int atuacao in atuacaoId.Distinct())
            {
                _validacoes.ValidarAtuacao(atuacao);
            }
        }

        private void ValidarCargo(List<int> cargoIds)
        {
            foreach (int cargo in cargoIds.Distinct())
            {
                _validacoes.ValidarCargo(cargo);
            }
        }

        private void ValidarProjetos(List<Guid> projetosIds)
        {
            foreach (Guid projetoId in projetosIds.Distinct())
            {
                _validacoes.ValidarProjeto(projetoId);
            }
        }

        private void ValidarTecnologias(List<int> tecnologiasIds)
        {
            foreach (int tecnologiaId in tecnologiasIds.Distinct())
            {
                _validacoes.ValidarTecnologia(tecnologiaId);
            }
        }

        public async Task<List<LerUsuarioDto>> ListarAsync(FiltroUsuarioDto filtro)
        {
            filtro ??= new FiltroUsuarioDto();
            ValidarFiltrosListagem(filtro);
            List<Usuario> usuarios = await _repository.ListarAsync(filtro);
            return ConversaoUsuario.ToDtoList(usuarios).ToList();
        }

        private void ValidarFiltrosListagem(FiltroUsuarioDto filtro)
        {
            var atuacaoIds = filtro.AtuacaoIds ?? [];
            var cargoIds = filtro.CargoIds ?? [];
            var projetosIds = filtro.ProjetosIds ?? [];
            var tecnologiasIds = filtro.TecnologiasIds ?? [];

            if (atuacaoIds.Count > 0)
            {
                ValidarAtuacao(atuacaoIds);
            }

            if (cargoIds.Count > 0)
            {
                ValidarCargo(cargoIds);
            }

            if (projetosIds.Count > 0)
            {
                ValidarProjetos(projetosIds);
            }

            if (tecnologiasIds.Count > 0)
            {
                ValidarTecnologias(tecnologiasIds);
            }

            if (filtro.TipoUsuarioId.HasValue)
                _validacoes.ValidarTipoUsuario(filtro.TipoUsuarioId);
        }

        public async Task<RespostaPaginadaDto<LerUsuarioDto>> ListarPaginadoAsync(FiltroUsuarioDto filtro)
        {
            filtro ??= new FiltroUsuarioDto();
            ValidarFiltrosListagem(filtro);
            var pagina = await _repository.ListarPaginadoAsync(filtro);
            return new RespostaPaginadaDto<LerUsuarioDto>
            {
                Items = ConversaoUsuario.ToDtoList(pagina.Items).ToList(),
                Page = pagina.Page,
                PageSize = pagina.PageSize,
                TotalItems = pagina.TotalItems,
                TotalPages = pagina.TotalPages
            };
        }

        public async Task<LerUsuarioDto> BuscarPorIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                throw new DomainException("ID inválido.");
            }

            await _tecnologiaService.SincronizarUsuarioAsync(id);

            Usuario? usuario = await _repository.BuscarPorIdAsync(id);

            if (usuario == null)
            {
                throw new DomainException("Usuário não encontrado.");
            }

            return ConversaoUsuario.ToDto(usuario);
        }

        public async Task CadastrarAsync(CriarUsuarioDto dto)
        {
            ValidarCriacao(dto);

            if (await _repository.EmailExistenteAsync(dto.EmailPessoal, Guid.Empty))
            {
                throw new DomainException(
                    "Já existe um usuário com este email.");
            }

            if (await _repository.EmailGitExistenteAsync(dto.EmailGit, Guid.Empty))
            {
                throw new DomainException(
                    "Já existe um usuário com este email GitHub.");
            }

            TipoUsuario colaborador =
                _tipoUsuarioRepository.BuscarPorCodigo(
                    CodigosTipoUsuario.Colaborador);

            if (colaborador == null)
            {
                throw new DomainException(
                    "O tipo de usuário Colaborador não está configurado.");
            }

            Usuario usuario = ConversaoUsuario.ToEntity(dto);
            usuario.UsuarioId = Guid.NewGuid();
            usuario.TipoUsuarioId = colaborador.TipoUsuarioId;
            usuario.Senha = null; // Será atribuida pelo email enviado ao email pessoal do colaborador
            usuario.Ativo = true;

            await _repository.CadastrarAsync(usuario);
            await _gameficacaoService.InicializarParaUsuarioAsync(usuario.UsuarioId);

            await _tecnologiaService.SincronizarUsuarioAsync(usuario.UsuarioId);

            await _autenticacaoService.SolicitarRedefinicaoSenhaAsync(
                new SolicitarRedefinicaoSenhaDto
                {
                    Email = usuario.EmailPessoal
                });
        }

        public async Task AtualizarAsync(AtualizarUsuarioDto dto, Guid id)
        {
            if (id == Guid.Empty)
            {
                throw new DomainException("ID inválido.");
            }

            if (dto == null)
            {
                throw new DomainException("Informe os dados do usuário.");
            }

            _validacoes.ValidarUsuario(id);

            dto.NomeUsuario?.Nome();
            dto.EmailPessoal?.EmailPessoal();

            if (await _repository.EmailExistenteAsync(dto.EmailPessoal!, id))
            {
                throw new DomainException("Já existe um usuário com este email pessoal.");
            }

            Usuario usuario = (await _repository.BuscarPorIdAsync(id))!;
            ConversaoUsuario.UpdateEntity(dto, usuario);
            await _repository.AtualizarAsync(usuario, id);
        }

        public async Task InativarAsync(Guid id)
        {
            _validacoes.ValidarUsuario(id);

            await _repository.InativarAsync(id);
        }

        private static void ValidarCriacao(CriarUsuarioDto dto)
        {
            if (dto == null)
            {
                throw new DomainException("Informe os dados do usuário.");
            }

            dto.NomeUsuario?.Nome();
            dto.EmailPessoal?.EmailPessoal();
            dto.EmailGit?.EmailGit();

            if (dto.CargoId <= 0)
            {
                throw new DomainException("Selecione o cargo do usuário.");
            }

            if (dto.AtuacaoId <= 0)
            {
                throw new DomainException("Selecione a atuação do usuário.");
            }
        }
    }
}
