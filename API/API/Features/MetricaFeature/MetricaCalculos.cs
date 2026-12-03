using API.Domains;
using API.DTOs.SonarQubeDto.ListagemDto;

namespace API.Features.MetricaFeature;

public static class MetricaCalculos
{
    private const decimal PenalidadeAtrasoPorDia = 2m;
    private const decimal PenalidadeInatividadePorDia = 5m;
    private const int DiasToleranciaSemAtividade = 2;

    public static int ObterPesoPrioridade(int prioridade)
    {
        return prioridade switch
        {
            1 => 3,
            2 => 2,
            3 => 1,
            _ => throw new ArgumentOutOfRangeException(
                nameof(prioridade),
                prioridade,
                "A prioridade deve ser 1, 2 ou 3.")
        };
    }

    // Agora recebe a sub-entidade de quantidade (antes recebia o DTO)
    public static void RegistrarPrioridade(
        MetricaQuantidade quantidade,
        int prioridade)
    {
        switch (prioridade)
        {
            case 1:
                quantidade.TicketsAltaConcluidos++;
                break;
            case 2:
                quantidade.TicketsMediaConcluidos++;
                break;
            case 3:
                quantidade.TicketsBaixaConcluidos++;
                break;
            default:
                throw new InvalidOperationException(
                    "A prioridade deve ser 1, 2 ou 3.");
        }
    }

    // Agora recebe a sub-entidade de velocidade
    public static void RegistrarResultadoComPrazo(
        MetricaVelocidade velocidade,
        DateTime prazo,
        DateTime dataEntrega)
    {
        velocidade.TicketsComPrazo++;
        int diasAtraso = CalcularDiasAtraso(prazo, dataEntrega);

        if (diasAtraso == 0)
        {
            velocidade.TicketsConcluidosNoPrazo++;
            return;
        }

        velocidade.TicketsConcluidosAtrasados++;
        velocidade.DiasAtrasoAcumulados += diasAtraso;
    }

    // Agora recebe a entidade e grava as notas nela
    public static void RecalcularNotas(FuncionarioMetrica metrica)
    {
        metrica.NotaQuantidade = CalcularNotaQuantidade(metrica);
        metrica.NotaVelocidade = CalcularNotaVelocidade(metrica);
    }

    public static decimal CalcularQualidade(MetricasAutorSonarDto metricas)
    {
        return Math.Round(
            (metricas.NivelManutencao
             + metricas.NivelConfiabilidade
             + metricas.NivelSeguranca) / 3m,
            2,
            MidpointRounding.AwayFromZero);
    }

    public static decimal CalcularPenalidadeInatividade(int diasSemAtividade)
    {
        int diasPuniveis = Math.Max(
            0,
            diasSemAtividade - DiasToleranciaSemAtividade);

        return diasPuniveis * PenalidadeInatividadePorDia;
    }

    public static int CalcularDiasSemAtividade(
        FuncionarioMetrica metrica,
        DateTime agora)
    {
        if (!metrica.UltimaAtividade.HasValue)
        {
            return 0;
        }
        return Math.Max(
            0,
            (agora.Date - metrica.UltimaAtividade.Value.Date).Days);
    }

    public static int CalcularDiasAtraso(DateTime prazo, DateTime dataFinal)
    {
        if (dataFinal <= prazo)
        {
            return 0;
        }
        return (dataFinal.Date - prazo.Date).Days;
    }

    public static bool EstaConcluido(Ticket ticket)
    {
        if (ticket.DataEntrega.HasValue)
        {
            return true;
        }

        string? status = ticket.StatusTicket?.NomeStatusTicket;
        return status is not null &&
            (status.Equals("Concluído", StringComparison.OrdinalIgnoreCase)
             || status.Equals("Concluido", StringComparison.OrdinalIgnoreCase)
             || status.Equals("Finalizado", StringComparison.OrdinalIgnoreCase)
             || status.Equals("Fechado", StringComparison.OrdinalIgnoreCase));
    }

    public static decimal LimitarNota(decimal nota) =>
        Math.Clamp(nota, 0m, 100m);

    // Instancia os três filhos, senão o service dá NullReferenceException
    public static FuncionarioMetrica CriarAtual(
        Guid usuarioId,
        PeriodoMetrica periodo)
    {
        return new FuncionarioMetrica
        {
            UsuarioId = usuarioId,
            PeriodoInicio = periodo.Inicio,
            PeriodoFim = periodo.Fim,
            NotaVelocidade = 100,
            DataAtualizacao = DateTime.UtcNow,
            MetricaVelocidade = new MetricaVelocidade(),
            MetricaQuantidade = new MetricaQuantidade(),
            MetricaQualidade = new MetricaQualidade()
        };
    }

    // Zera os contadores dos três filhos
    public static void ResetarParaNovoPeriodo(
        FuncionarioMetrica metrica,
        PeriodoMetrica proximoPeriodo)
    {
        var q = metrica.MetricaQuantidade;
        q.TicketsAtribuidos = 0;
        q.TicketsConcluidos = 0;
        q.TicketsAltaConcluidos = 0;
        q.TicketsMediaConcluidos = 0;
        q.TicketsBaixaConcluidos = 0;
        q.PontosQuantidade = 0;

        var v = metrica.MetricaVelocidade;
        v.TicketsComPrazo = 0;
        v.TicketsConcluidosNoPrazo = 0;
        v.TicketsConcluidosAtrasados = 0;
        v.TicketsAbertosAtrasados = 0;
        v.DiasAtrasoAcumulados = 0;
        v.DiasSemAtividade = 0;

        // MetricaQualidade NÃO é zerada: a qualidade vem do Sonar e
        // o comportamento original não a resetava a cada período.

        metrica.UltimaAtividade = null;
        metrica.NotaQuantidade = 0;
        metrica.NotaVelocidade = 100;
        metrica.PeriodoInicio = proximoPeriodo.Inicio;
        metrica.PeriodoFim = proximoPeriodo.Fim;
        metrica.DataAtualizacao = DateTime.UtcNow;
    }

    private static decimal CalcularNotaQuantidade(FuncionarioMetrica metrica)
    {
        int diasPeriodo = Math.Max(
            1,
            (metrica.PeriodoFim.Date - metrica.PeriodoInicio.Date).Days + 1);
        decimal meses = Math.Max(1m, diasPeriodo / 30.44m);
        decimal media = metrica.MetricaQuantidade.PontosQuantidade / meses;

        if (media <= 0)
        {
            return 0;
        }
        if (media <= 7)
        {
            return Math.Round(
                media / 7m * 70m,
                2,
                MidpointRounding.AwayFromZero);
        }
        if (media >= 10)
        {
            return 100;
        }

        return Math.Round(
            70m + ((media - 7m) / 3m * 30m),
            2,
            MidpointRounding.AwayFromZero);
    }

    private static decimal CalcularNotaVelocidade(FuncionarioMetrica metrica)
    {
        var velocidade = metrica.MetricaVelocidade;

        if (velocidade.TicketsComPrazo == 0)
        {
            return 100;
        }

        return LimitarNota(
            100 - velocidade.DiasAtrasoAcumulados * PenalidadeAtrasoPorDia);
    }
}