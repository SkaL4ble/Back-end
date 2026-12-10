
using API.Domains;
using API.DTOs.TecnologiaDto;
using API.DTOs.GitHubDto;

namespace API.Applications.Conversoes.ConversoesDeDto.ConversaoTecnologiaDto;

public class ConversaoTecnologia
{
    // =========================================================
    // DOMAIN -> DTO
    // =========================================================

    public static ListarTecnologiaDto ConverterParaDto(
        Tecnologia tecnologia)
    {
        return new ListarTecnologiaDto
        {
            TecnologiaId = tecnologia.TecnologiaId,
            NomeTecnologia = tecnologia.NomeTecnologia
        };
    }

    // =========================================================
    // DTO -> DOMAIN
    // =========================================================

    public static Tecnologia ConverterParaDomain(
        CriarTecnologiaDto tecnologiaDto)
    {
        return new Tecnologia
        {
            NomeTecnologia = tecnologiaDto.NomeTecnologia
        };
    }

    // =========================================================
    // DOMAIN -> GITHUB PERCENTUAL DTO
    // =========================================================

    public static GitHubTecnologiaPercentualDto ConverterParaGitHubPercentualDto(
        Tecnologia tecnologia,
        decimal percentual)
    {
        return new GitHubTecnologiaPercentualDto
        {
            TecnologiaId = tecnologia.TecnologiaId,
            NomeTecnologia = tecnologia.NomeTecnologia,
            PercentualGitHub = percentual
        };
    }


    public static GitHubTecnologiaSyncDto ConverterParaGitHubSyncDto(
        string alvo,
        string identificador,
        int repositoriosAnalisados,
        decimal bytesTotais,
        List<GitHubTecnologiaPercentualDto> tecnologias,
        List<string> semCorrespondencia)
    {
        return new GitHubTecnologiaSyncDto
        {
            Alvo = alvo,
            IdentificadorGitHub = identificador,
            RepositoriosAnalisados = repositoriosAnalisados,
            BytesAnalisados = (long)bytesTotais,
            SincronizadoEmUtc = DateTime.UtcNow,
            Tecnologias = tecnologias,
            LinguagensSemTecnologiaCadastrada = semCorrespondencia
        };
    }
}
