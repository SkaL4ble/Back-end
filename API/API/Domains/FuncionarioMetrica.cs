using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class FuncionarioMetrica
{
    public Guid UsuarioId { get; set; }

    public Guid MetricaQuantidadeId { get; set; }

    public Guid MetricaVelocidadeId { get; set; }

    public Guid MetricaQualidadeId { get; set; }

    public DateTime PeriodoInicio { get; set; }

    public DateTime PeriodoFim { get; set; }

    public decimal NotaQuantidade { get; set; }

    public decimal NotaVelocidade { get; set; }

    public decimal QualidadeSonar { get; set; }

    public DateTime? UltimaAtividade { get; set; }

    public DateTime DataAtualizacao { get; set; }

    public virtual MetricaQualidade MetricaQualidade { get; set; } = null!;

    public virtual MetricaQuantidade MetricaQuantidade { get; set; } = null!;

    public virtual MetricaVelocidade MetricaVelocidade { get; set; } = null!;

    public virtual Usuario Usuario { get; set; } = null!;
}
