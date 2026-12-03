using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class Log_FuncionarioMetrica
{
    public long Log_FuncionarioMetricaId { get; set; }

    public Guid UsuarioId { get; set; }

    public long Log_MetricaQuantidadeId { get; set; }

    public long Log_MetricaVelocidadeId { get; set; }

    public long Log_MetricaQualidadeId { get; set; }

    public DateTime PeriodoInicio { get; set; }

    public DateTime PeriodoFim { get; set; }

    public decimal NotaQuantidade { get; set; }

    public decimal NotaVelocidade { get; set; }

    public decimal NotaQualidade { get; set; }

    public DateTime DataFechamento { get; set; }

    public virtual Log_MetricaQualidade Log_MetricaQualidade { get; set; } = null!;

    public virtual Log_MetricaQuantidade Log_MetricaQuantidade { get; set; } = null!;

    public virtual Log_MetricaVelocidade Log_MetricaVelocidade { get; set; } = null!;

    public virtual Usuario Usuario { get; set; } = null!;
}
