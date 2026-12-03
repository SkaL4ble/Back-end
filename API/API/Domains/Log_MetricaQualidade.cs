using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class Log_MetricaQualidade
{
    public long Log_MetricaQualidadeId { get; set; }

    public decimal QualidadeManutencao { get; set; }

    public decimal QualidadeConfiabilidade { get; set; }

    public decimal QualidadeSeguranca { get; set; }

    public int IssuesManutencao { get; set; }

    public int IssuesConfiabilidade { get; set; }

    public int IssuesSeguranca { get; set; }

    public DateTime? DataQualidadeSonar { get; set; }

    public virtual ICollection<Log_FuncionarioMetrica> Log_FuncionarioMetrica { get; set; } = new List<Log_FuncionarioMetrica>();
}
