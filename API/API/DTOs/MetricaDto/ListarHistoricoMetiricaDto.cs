namespace API.DTOs.MetricaDto;

public sealed class ListarHistoricoMetricaDto
{
    public long Log_MetricaId { get; init; }
    public Guid UsuarioId { get; init; }
    public DateTime PeriodoInicio { get; init; }
    public DateTime PeriodoFim { get; init; }
    public decimal NotaQuantidade { get; init; }
    public decimal NotaVelocidade { get; init; }
    public decimal NotaQualidade { get; init; }
    public int TicketsAtribuidos { get; init; }
    public int TicketsConcluidos { get; init; }
    public int TicketsAltaConcluidos { get; init; }
    public int TicketsMediaConcluidos { get; init; }
    public int TicketsBaixaConcluidos { get; init; }
    public decimal PontosQuantidade { get; init; }
    public int TicketsComPrazo { get; init; }
    public int TicketsConcluidosNoPrazo { get; init; }
    public int TicketsConcluidosAtrasados { get; init; }
    public int TicketsAbertosAtrasados { get; init; }
    public int DiasAtrasoAcumulados { get; init; }
    public int DiasSemAtividade { get; init; }
    public decimal QualidadeSonar { get; init; }
    public decimal? QualidadeManutencao { get; init; }
    public decimal? QualidadeConfiabilidade { get; init; }
    public decimal? QualidadeSeguranca { get; init; }
    public int IssuesManutencao { get; init; }
    public int IssuesConfiabilidade { get; init; }
    public int IssuesSeguranca { get; init; }
    public DateTime? DataQualidadeSonar { get; init; }
    public DateTime DataFechamento { get; init; }
}
