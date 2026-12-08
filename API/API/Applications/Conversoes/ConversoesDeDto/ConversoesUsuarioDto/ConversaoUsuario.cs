using API.Domains;
using API.DTOs.UsuarioDto;
using API.DTOs.TecnologiaDto;

namespace API.Applications.Conversoes.ConversoesDeDto.ConversoesUsuarioDto
{
    public static class ConversaoUsuario
    {
        // LEITURA (entidade -> DTO)
        public static LerUsuarioDto ToDto(Usuario entity)
        {
            if (entity == null) return null;

            return new LerUsuarioDto
            {
                UsuarioId = entity.UsuarioId,
                NomeUsuario = entity.NomeUsuario,
                NomeGit = entity.NomeUsuarioGit,
                EmailPessoal = entity.EmailPessoal,
                EmailGitPrincipal = entity.EmailGitPrincipal,
                EmailsGit = entity.UsuarioEmailGit != null
                    ? new List<string> { entity.UsuarioEmailGit.EmailGit }
                    : new List<string>(),
                DataAdmissao = entity.DataAdmissao,
                TipoUsuario = entity.TipoUsuario?.NomeTipoUsuario,
                Cargo = entity.Cargo?.NomeCargo,
                Atuacao = entity.Atuacao?.NomeAtuacao,
                Ativo = entity.Ativo,
                TipoUsuarioId = entity.TipoUsuarioId,
                CargoId = entity.CargoId,
                AtuacaoId = entity.AtuacaoId,
                ProjetosIds = entity.Projeto?
                    .Select(projeto => projeto.ProjetoId)
                    .ToList() ?? new List<Guid>(),
                TicketsIds = entity.TicketUsuario?
                    .Select(ticket => ticket.TicketId)
                    .ToList() ?? new List<int>(),
                TecnologiasIds = entity.TecnologiaUsuario?
                    .Select(tecnologia => tecnologia.TecnologiaId)
                    .ToList() ?? new List<int>(),
                Tecnologias = entity.TecnologiaUsuario?
                    .Select(vinculo => new ListarTecnologiaDto
                    {
                        TecnologiaId = vinculo.TecnologiaId,
                        NomeTecnologia = vinculo.Tecnologia?.NomeTecnologia ?? string.Empty,
                        PercentualGitHub = vinculo.PercentualGitHub
                    })
                    .ToList() ?? new List<ListarTecnologiaDto>()
            };
        }

        // LEITURA DE LISTA (entidades -> lista de DTOs)
        public static IEnumerable<LerUsuarioDto> ToDtoList(IEnumerable<Usuario> entities)
        {
            if (entities == null) return Enumerable.Empty<LerUsuarioDto>();

            return entities.Select(ToDto).ToList();
        }

        // CRIAÇÃO (DTO -> nova entidade)
        public static Usuario ToEntity(CriarUsuarioDto dto)
        {
            if (dto == null) return null;

            var usuario = new Usuario
            {
                UsuarioId = Guid.NewGuid(),
                NomeUsuario = dto.NomeUsuario,
                NomeUsuarioGit = dto.NomeGit,
                EmailPessoal = dto.EmailPessoal,
                EmailGitPrincipal = dto.EmailGit,
                DataAdmissao = dto.DataAdmissao,
                CargoId = dto.CargoId,
                AtuacaoId = dto.AtuacaoId,
            };

            usuario.UsuarioEmailGit = new UsuarioEmailGit
            {
                UsuarioId = usuario.UsuarioId,
                NomeGit = usuario.NomeUsuarioGit,
                EmailGit = dto.EmailGit
            };

            return usuario;
        }

        // ATUALIZAÇÃO (DTO -> entidade existente)
        public static void UpdateEntity(AtualizarUsuarioDto dto, Usuario entity)
        {
            if (dto == null || entity == null) return;

            entity.NomeUsuario = dto.NomeUsuario;
            entity.EmailPessoal = dto.EmailPessoal;
            entity.DataAdmissao = dto.DataAdmissao;
            entity.CargoId = dto.CargoId;
            entity.AtuacaoId = dto.AtuacaoId;
        }

        // PATCH DE SENHA (DTO -> entidade existente)
        public static void UpdatePassword(AtribuirSenha dto, Usuario entity)
        {
            if (dto == null || entity == null) return;

            entity.Senha = dto.Senha;
        }
    }
}
