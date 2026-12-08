using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class MetricaQualidade
{
    public Guid UsuarioId { get; set; }

    public DateTime PeriodoInicio { get; set; }

    public DateTime PeriodoFim { get; set; }

    public decimal QualidadeSonar { get; set; }

    public decimal QualidadeManutencao { get; set; }

    public decimal QualidadeConfiabilidade { get; set; }

    public decimal QualidadeSeguranca { get; set; }

    public int IssuesManutencao { get; set; }

    public int IssuesConfiabilidade { get; set; }

    public int IssuesSeguranca { get; set; }

    public DateTime? DataUltimaQualidadeSonar { get; set; }

    public DateTime DataAtualizacao { get; set; }

    public virtual Usuario Usuario { get; set; } = null!;
}
