using API.Domains;
using API.DTOs.DocumentacaoDto;
using API.DTOs.ProjetoDto;
using System.Globalization;

namespace API.Applications.Conversoes.ConversoesDeDto.ConversoesProjetoDto;

public static class ConversaoProjeto
{
    public static ListarProjetoDto ConverterParaDto(Projeto projeto)
    {
        return new ListarProjetoDto
        {
            ProjetoId = projeto.ProjetoId,
            Nome = projeto.NomeProjeto,
            Descricao = projeto.Descricao,
            LinkRepositorio = projeto.LinkRepositorio,
            AutorId = projeto.Autor,
            NomeAutor = projeto.AutorNavigation?.NomeUsuario ?? string.Empty,
            StatusId = projeto.StatusProjetoId,
            Status = projeto.StatusProjeto?.NomeStatusProjeto ?? string.Empty,
            TipoId = projeto.TipoProjetoId,
            NomeTipo = projeto.TipoProjeto?.NomeTipoProjeto ?? string.Empty,

            Prazo = projeto.Prazo.HasValue
                ? projeto.Prazo.Value.ToString(
                    "dd/MM/yyyy",
                    CultureInfo.InvariantCulture)
                : null,

            UsuariosId = projeto.Usuario?.Select(u => u.UsuarioId).ToList() ?? new List<Guid>(),
            QuantidadeColaboradores = projeto.Usuario?.Count ?? 0,

            DataCriacao = projeto.DataCriacao.HasValue
                ? projeto.DataCriacao.Value.ToString(
                    "dd/MM/yyyy",
                    CultureInfo.InvariantCulture)
                : null,
            Documentacoes = projeto.DocumentacaoProjeto?
                .Select(d => new ListarDocumentacaoDto
                {
                    DocumentacaoId = d.DocumentacaoId,
                    ProjetoId = d.ProjetoId,
                    Documentacao = d.LinkDocumentacao
                })
                .ToList() ?? new List<ListarDocumentacaoDto>(),
        };
    }

    public static Projeto ConverterParaDomain(CriarProjetoDto dto, Guid projetoId, Guid autorId)
    {
        return new Projeto
        {
            ProjetoId = projetoId,
            NomeProjeto = dto.Nome!.Trim(),
            Descricao = string.IsNullOrWhiteSpace(dto.Descricao) ? null : dto.Descricao.Trim(),
            LinkRepositorio = dto.LinkRepositorio!.Trim(),
            Autor = autorId,
            StatusProjetoId = dto.StatusId,
            TipoProjetoId = dto.TipoId,
            Prazo = dto.Prazo,
            Ativo = true,
            DataCriacao = DateTime.UtcNow,
            DocumentacaoProjeto = dto.Documentacoes?
                .Select(documentacao => new DocumentacaoProjeto
                {
                    ProjetoId = projetoId,
                    LinkDocumentacao = documentacao.LinkDocumentacao.Trim()
                })
                .ToList() ?? new List<DocumentacaoProjeto>()
        };
    }
}
