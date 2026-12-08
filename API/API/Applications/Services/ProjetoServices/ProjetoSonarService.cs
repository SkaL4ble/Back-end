using API.Applications.Conversoes.ConversoesDeDto.ConversoesSonarQubeDto;
using API.Applications.Integrations;
using API.Applications.Services.MetricasServices;
using API.Applications.Services.SonarQubeService;
using API.Applications.Services.UsuarioServices;
using API.Applications.Validacoes;
using API.Domains;
using API.DTOs.MetricaDto;
using API.DTOs.SonarQubeDto;
using API.DTOs.SonarQubeDto.ListagemDto;
using API.DTOs.SonarQubeDto.WorkFlowDto;
using API.DTOs.UsuarioDto;
using API.Exceptions;
using API.Features.SonarQubeFeature;
using API.Interfaces.ProjetoInterfaces;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace API.Applications.Services.ProjetoService.ProjetoServices;

public class ProjetoSonarService
{
    private readonly IProjetoSonarRepository _repository;
    private readonly ValidacoesGerais _validacoes;
    private readonly SonarService _sonar;
    private readonly CriptografiaService _criptografia;
    private readonly UsuarioService _usuarioService;
    private readonly MetricasService _metricasService;
    private readonly string _urlBase;

    public ProjetoSonarService(
        IProjetoSonarRepository repository,
        SonarService sonar,
        ValidacoesGerais validacoes,
        CriptografiaService criptografia,
        IConfiguration config,
        UsuarioService usuarioService,
        MetricasService metricasService)
    {
        _repository = repository;
        _sonar = sonar;
        _criptografia = criptografia;
        _urlBase = (config["SonarQube:UrlBase"] ?? string.Empty).TrimEnd('/');
        _usuarioService = usuarioService;
        _metricasService = metricasService;
        _validacoes = validacoes;
    }

    // ============================== CRIACAO ==============================

    public async Task<List<ListarWorkFlowDto>> ListarTiposWorkflowAsync(
        CancellationToken cancellationToken = default)
    {
        var workflows = await _repository.ObterWorkflowsAsync(cancellationToken);
        return workflows
            .Select(ConversaoSonarQube.ConverterWorkFlowParaDto)
            .ToList();
    }

    public async Task<ListarProjetoSonarDto> CriarProjetoAsync(
        CriarProjetoSonarDto dto,
        CancellationToken cancellationToken = default)
    {
        _validacoes.ValidarProjeto(dto.ProjetoId);

        var nome = _validacoes.NormalizarNome(dto.Nome);
        var descricao = _validacoes.NormalizarNome(dto.Descricao, 3, 500);
        var chave = GerarChave(nome);

        await _sonar.CriarProjetoAsync(chave, nome);

        return await RegistrarAsync(
            dto.ProjetoId,
            chave,
            nome,
            descricao,
            "LOCAL",
            dto.WorkflowId,
            cancellationToken);
    }

    public async Task<ListarProjetoSonarDto> CriarProjetoSonarJuntoAProjetoAsync(
        Projeto projeto,
        int workflowId,
        CancellationToken cancellationToken = default)
    {
        var nome = _validacoes.NormalizarNome(projeto.NomeProjeto);
        var descricao = _validacoes.NormalizarNome(projeto.Descricao, 3, 500);

        if (!await _repository.WorkflowExisteAsync(workflowId, cancellationToken))
            workflowId = 1;

        var chave = GerarChave(nome);
        await _sonar.CriarProjetoAsync(chave, nome);

        return await RegistrarAsync(
            projeto.ProjetoId,
            chave,
            nome,
            descricao,
            "LOCAL",
            workflowId,
            cancellationToken);
    }

    // Chave do SonarQube: só aceita letras, números, '-', '_', '.' e ':'.
    // O sufixo aleatório evita colisão entre projetos com o mesmo nome.
    public string GerarChave(string nome)
    {
        var semAcento = new string(nome.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .ToArray());

        var slug = Regex.Replace(semAcento.ToLowerInvariant(), @"[^a-z0-9._:-]+", "-").Trim('-');
        if (slug.Length == 0)
            slug = "projeto";
        if (slug.Length > 100)
            slug = slug[..100];

        return $"{slug}-{Guid.NewGuid().ToString("N")[..8]}";
    }

    // ============================== CONSULTAS E TOKENS ==============================

    public async Task<ListarProjetoSonarDto> ObterPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var projetoSonar = await BuscarOuFalharSonarAsync(id, cancellationToken);
        var dto = ConversaoSonarQube.ConverterParaDto(projetoSonar, _urlBase);

        return dto ?? throw new DomainException("ID inválido.");
    }

    public async Task<string> ObterTokenSonarAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var projetoSonar = await BuscarOuFalharSonarAsync(id, cancellationToken);
        return DesprotegerToken(projetoSonar.TokenSonarCriptografado);
    }

    public async Task<ConfiguracaoSonarQubeDto> ObterConfiguracaoAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var projetoSonar = await BuscarOuFalharSonarAsync(id, cancellationToken);
        const string branch = "develop";

        var token = DesprotegerToken(projetoSonar.TokenSonarCriptografado);
        var yaml = ModeloWorkflowSonar.Gerar(projetoSonar.WorkflowId, projetoSonar.ChaveSonar, branch);

        return new ConfiguracaoSonarQubeDto
        {
            ProjetoSonarId = projetoSonar.ProjetoSonarId,
            ChaveSonar = projetoSonar.ChaveSonar,
            TokenSonar = token,
            UrlSonarQube = _urlBase,
            Branch = branch,
            ConteudoYaml = yaml,
            SecretsGithub =
            [
                new()
                {
                    Nome = "SONAR_TOKEN",
                    Descricao = "Token de análise gerado para este projeto",
                    Valor = token
                },
                new()
                {
                    Nome = "SONAR_HOST_URL",
                    Descricao = "URL base do servidor SonarQube",
                    Valor = _urlBase
                }
            ]
        };
    }

    public async Task<List<IssueSonarDto>> ListarIssuesAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var projetoSonar = await BuscarOuFalharSonarAsync(id, cancellationToken);
        return await _sonar.ListarIssuesAsync(projetoSonar.ChaveSonar);
    }

    public async Task<QuantidadeIssuesProjetoDto> ObterQuantidadeIssuesPorProjetoAsync(Guid projetoId)
    {
        string chaveProjeto = await _repository.ObterChaveSonarPorProjetoAsync(projetoId)
            ?? throw new DomainException("Projeto do SonarQube não encontrado.");

        return await _sonar.ObterQuantidadeIssuesPorProjetoAsync(chaveProjeto);
    }

    public async Task<List<IssueSonarDto>> ListarIssuesPorUsuarioAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _usuarioService.BuscarPorIdAsync(usuarioId);
        return await ListarIssuesPorUsuarioInternoAsync(usuarioId, usuario, cancellationToken);
    }

    // ============================== METRICAS ================================

    public async Task<MetricasAutorSonarDto> ObterMetricasPorUsuarioAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _usuarioService.BuscarPorIdAsync(usuarioId);
        var emailAutor = usuario.EmailPessoal?.Trim();

        if (string.IsNullOrWhiteSpace(emailAutor))
            throw new DomainException("O funcionário não possui e-mail cadastrado.");

        var issues = await ListarIssuesPorUsuarioInternoAsync(usuarioId, usuario, cancellationToken);

        var issuesManutencao = issues.Where(EhIssueDeManutencao).ToList();
        var issuesConfiabilidade = issues.Where(EhIssueDeConfiabilidade).ToList();
        var issuesSeguranca = issues.Where(EhIssueDeSeguranca).ToList();

        var metricas = new MetricasAutorSonarDto
        {
            UsuarioId = usuarioId,
            Autor = emailAutor,
            TotalIssues = issues.Count,
            IssuesManutencao = issuesManutencao.Count,
            IssuesConfiabilidade = issuesConfiabilidade.Count,
            IssuesSeguranca = issuesSeguranca.Count,
            NivelManutencao = CalcularNivel(issuesManutencao),
            NivelConfiabilidade = CalcularNivel(issuesConfiabilidade),
            NivelSeguranca = CalcularNivel(issuesSeguranca)
        };

        metricas.NivelGeral = CalcularMediaGeral(
            metricas.NivelManutencao,
            metricas.NivelConfiabilidade,
            metricas.NivelSeguranca);

        await _metricasService.AtualizarQualidadeSonarAsync(
            usuarioId,
            metricas,
            cancellationToken);

        foreach (var issue in issues)
        {
            var esforco = ConverterEsforcoParaMinutos(issue.EsforcoRemediacao);

            metricas.EsforcoTotalMinutos += esforco;
            AdicionarSeveridade(metricas, issue.Severidade);

            if (EhIssueDeManutencao(issue))
                metricas.EsforcoManutencaoMinutos += esforco;

            if (EhIssueDeConfiabilidade(issue))
                metricas.EsforcoConfiabilidadeMinutos += esforco;

            if (EhIssueDeSeguranca(issue))
                metricas.EsforcoSegurancaMinutos += esforco;
        }

        return metricas;
    }

    // ============================== AUXILIARES PRIVADOS ==============================

    private async Task<ProjetoSonar> BuscarOuFalharSonarAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        await _repository.ObterPorIdAsync(id, cancellationToken)
        ?? throw new DomainException("Projeto do SonarQube não encontrado.");

    private string DesprotegerToken(string tokenCriptografado)
    {
        try
        {
            return _criptografia.Desproteger(tokenCriptografado);
        }
        catch (CryptographicException)
        {
            throw new DomainException("Não foi possível ler o token salvo (a chave de criptografia mudou).");
        }
    }

    // Gera o token de análise e salva tudo no banco. Se o salvamento falhar,
    // remove o projeto recém-criado no SonarQube para não deixar registro órfão.
    private async Task<ListarProjetoSonarDto> RegistrarAsync(
        Guid projetoId,
        string chave,
        string nome,
        string? descricao,
        string origem,
        int workflowId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var tokenSonar = await _sonar.GerarTokenAnaliseAsync(chave);

            var entidade = new ProjetoSonar
            {
                ProjetoId = projetoId,
                ChaveSonar = chave,
                NomeSonar = nome,
                Descricao = descricao,
                Origem = origem,
                WorkflowId = workflowId,
                TokenSonarCriptografado = _criptografia.Proteger(tokenSonar),
                DataCriacao = DateTime.UtcNow
            };

            await _repository.AdicionarAsync(entidade, cancellationToken);

            var dto = ConversaoSonarQube.ConverterParaDto(entidade, _urlBase);
            dto.TokenAnalise = new TokenSonarDto { Token = tokenSonar };
            return dto;
        }
        catch
        {
            try { await _sonar.ExcluirProjetoAsync(chave); } catch { /* melhor esforço */ }
            throw;
        }
    }

    private async Task<List<IssueSonarDto>> ListarIssuesPorUsuarioInternoAsync(
    Guid usuarioId,
    LerUsuarioDto usuario,
    CancellationToken cancellationToken)
    {
        // ANÁLISE DE MÚLTIPLOS E-MAILS GIT
        //var emailsGit = (usuario.EmailsGit ?? Enumerable.Empty<string>())
        //    .Where(email => !string.IsNullOrWhiteSpace(email))
        //    .Select(email => email.Trim())
        //    .Distinct(StringComparer.OrdinalIgnoreCase)
        //    .ToList();

        //if (emailsGit.Count == 0)
        //    throw new DomainException("O funcionário não possui e-mail git cadastrado.");

        var idsProjetos = await _repository.ListarIdsPorUsuarioAsync(
            usuarioId, cancellationToken);

        if (idsProjetos.Count == 0)
            throw new DomainException("O funcionário não está cadastrado em nenhum projeto.");

        var chavesSonarLista = new List<string>();

        foreach (var projetoId in idsProjetos)
        {
            var chaves = await _repository.ListarChavesSonarPorProjetoAsync(
                projetoId, cancellationToken);

            chavesSonarLista.AddRange(chaves);
        }

        var chavesSonar = chavesSonarLista
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var issuesDoFuncionario = new List<IssueSonarDto>();

        // ANÁLISE DE MÚLTIPLOS E-MAILS GIT
        //foreach (var chaveSonar in chavesSonar)
        //{
        //    foreach (var email in emailsGit)
        //    {
        //        var issues = await _sonar.ListarIssuesPorFuncionarioAsync(
        //            chaveSonar, email);
        //
        //        issuesDoFuncionario.AddRange(issues);
        //    }
        //}

        // ANÁLISE APENAS DO E-MAIL GIT PRINCIPAL
        if (string.IsNullOrWhiteSpace(usuario.EmailGitPrincipal))
            throw new DomainException("O funcionário não possui e-mail git principal cadastrado.");

        foreach (var chaveSonar in chavesSonar)
        {
            var issues = await _sonar.ListarIssuesPorFuncionarioAsync(
                chaveSonar,
                usuario.EmailGitPrincipal.Trim());

            issuesDoFuncionario.AddRange(issues);
        }

        return issuesDoFuncionario
            .GroupBy(issue => issue.Chave, StringComparer.OrdinalIgnoreCase)
            .Select(grupo => grupo.First())
            .OrderBy(issue => issue.DataCriacao)
            .ToList();
    }

    private static bool EhIssueDeManutencao(IssueSonarDto issue) =>
        string.Equals(issue.Tipo, "CODE_SMELL", StringComparison.OrdinalIgnoreCase);

    private static bool EhIssueDeConfiabilidade(IssueSonarDto issue) =>
        string.Equals(issue.Tipo, "BUG", StringComparison.OrdinalIgnoreCase);

    private static bool EhIssueDeSeguranca(IssueSonarDto issue) =>
        string.Equals(issue.Tipo, "VULNERABILITY", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(issue.Tipo, "SECURITY_HOTSPOT", StringComparison.OrdinalIgnoreCase);

    private static decimal CalcularNivel(IReadOnlyCollection<IssueSonarDto> issues)
    {
        if (issues.Count == 0)
            return 100m;

        var media = issues
            .Select(issue => PontuacaoDaIssue(issue.Severidade))
            .Average();

        return Math.Round(
            Math.Clamp((decimal)media, 0m, 100m),
            2,
            MidpointRounding.AwayFromZero);
    }

    private static decimal CalcularMediaGeral(
        decimal manutencao,
        decimal confiabilidade,
        decimal seguranca) =>
        Math.Round(
            (manutencao + confiabilidade + seguranca) / 3m,
            2,
            MidpointRounding.AwayFromZero);

    private static decimal PontuacaoDaIssue(string? severidade)
    {
        var penalidade = severidade?.Trim().ToUpperInvariant() switch
        {
            "INFO" => 2m,
            "MINOR" => 10m,
            "MAJOR" => 25m,
            "CRITICAL" => 50m,
            "BLOCKER" => 80m,
            _ => 25m
        };

        return 100m - penalidade;
    }

    private static void AdicionarSeveridade(MetricasAutorSonarDto metricas, string? severidade)
    {
        switch (severidade?.Trim().ToUpperInvariant())
        {
            case "INFO":
                metricas.IssuesInfo++;
                break;

            case "MINOR":
                metricas.IssuesBaixa++;
                break;

            case "MAJOR":
                metricas.IssuesMedia++;
                break;

            case "CRITICAL":
                metricas.IssuesAlta++;
                break;

            case "BLOCKER":
                metricas.IssuesBloqueadora++;
                break;
        }
    }

    private static int ConverterEsforcoParaMinutos(string? esforco)
    {
        if (string.IsNullOrWhiteSpace(esforco))
            return 0;

        var valor = esforco.Trim().ToLowerInvariant();

        if (valor.EndsWith("min") &&
            decimal.TryParse(
                valor[..^3].Trim(),
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out var minutos))
        {
            return (int)Math.Round(minutos);
        }

        if (valor.EndsWith("h") &&
            decimal.TryParse(
                valor[..^1].Trim(),
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out var horas))
        {
            return (int)Math.Round(horas * 60m);
        }

        if (valor.EndsWith("d") &&
            decimal.TryParse(
                valor[..^1].Trim(),
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out var dias))
        {
            // Um dia de trabalho do SonarQube equivale a 8 horas.
            return (int)Math.Round(dias * 8m * 60m);
        }

        return 0;
    }
}