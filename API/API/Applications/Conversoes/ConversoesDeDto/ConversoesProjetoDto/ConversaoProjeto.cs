using API.Applications.Conversoes.ConversoesDeDto.ConversaoTecnologiaDto;
using API.Domains;
using API.DTOs.DocumentacaoDto;
using API.DTOs.ProjetoDto;
using API.DTOs.TecnologiaDto;
using System.Globalization;

namespace API.Applications.Conversoes.ConversoesDeDto.ConversoesProjetoDto;

public static class ConversaoProjeto
{
    public static ListarProjetoDto ConverterParaDto(Projeto projeto)
    {
        var projetoSonar = projeto.ProjetoSonar?
            .OrderByDescending(p => p.DataCriacao)
            .FirstOrDefault();

        return new ListarProjetoDto
        {
            ProjetoId = projeto.ProjetoId,
            ProjetoSonarId = projetoSonar?.ProjetoSonarId,
            ChaveSonar = projetoSonar?.ChaveSonar,
            Nome = projeto.NomeProjeto,
            Descricao = projeto.Descricao,
            LinkRepositorio = projeto.LinkRepositorio,
            AutorId = projeto.Autor,
            NomeAutor = projeto.AutorNavigation?.NomeUsuario ?? string.Empty,
            StatusId = projeto.StatusProjetoId,
            Status = projeto.StatusProjeto?.NomeStatusProjeto ?? string.Empty,
            TipoId = projeto.TipoProjetoId,
            NomeTipo = projeto.TipoProjeto?.NomeTipoProjeto ?? string.Empty,

            Tecnologias = projeto.ProjetoTecnologia?
                .Where(vinculo => vinculo.Tecnologia != null)
                .Select(vinculo =>
                {
                    var dto = ConversaoTecnologia.ConverterParaDto(vinculo.Tecnologia);
                    dto.PercentualGitHub = vinculo.PercentualGitHub;
                    return dto;
                })
                .ToList() ?? new List<ListarTecnologiaDto>(),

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
                .Select(ConverterDocumentacoesParaDto)
                .ToList() ?? new List<ListarDocumentacoesPorProjeto>()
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
            ProjetoTecnologia = dto.TecnologiasIds?
                .Distinct()
                .Select(tecnologiaId => new ProjetoTecnologia
                {
                    ProjetoId = projetoId,
                    TecnologiaId = tecnologiaId
                })
                .ToList() ?? new List<ProjetoTecnologia>(),
            Usuario = dto.UsuariosId?
                .Where(usuarioId => usuarioId.HasValue)
                .Select(usuarioId => usuarioId.GetValueOrDefault())
                .Distinct()
                .Select(usuarioId => new Usuario
                {
                    UsuarioId = usuarioId
                })
                .ToList() ?? new List<Usuario>(),
            DocumentacaoProjeto = dto.Documentacoes?
                .Where(link => !string.IsNullOrWhiteSpace(link))
                .Select(link => new DocumentacaoProjeto
                {
                    ProjetoId = projetoId,
                    LinkDocumentacao = link.Trim()
                })
                .ToList() ?? new List<DocumentacaoProjeto>()
        };
    }

    public static ListarDocumentacoesPorProjeto ConverterDocumentacoesParaDto(DocumentacaoProjeto documentacao)
    {
        return new ListarDocumentacoesPorProjeto
        {
            DocumentacaoId = documentacao.DocumentacaoId,
            Documentacao = documentacao.LinkDocumentacao
        };
    }
}
