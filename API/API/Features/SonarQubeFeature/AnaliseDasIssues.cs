using API.DTOs.SonarQubeDto.ListagemDto;

namespace API.Features.SonarQubeFeature
{
    public class AnaliseDasIssues
    {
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
    }
}
