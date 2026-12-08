using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class MetricaVelocidade
{
    public Guid UsuarioId { get; set; }

    public DateTime PeriodoInicio { get; set; }

    public DateTime PeriodoFim { get; set; }

    public int TicketsComPrazo { get; set; }

    public int TicketsConcluidosNoPrazo { get; set; }

    public int TicketsConcluidosAtrasados { get; set; }

    public int TicketsAbertosAtrasados { get; set; }

    public int DiasAtrasoAcumulados { get; set; }

    public int DiasSemAtividade { get; set; }

    public decimal NotaVelocidade { get; set; }

    public DateTime? UltimaAtividade { get; set; }

    public DateTime DataAtualizacao { get; set; }

    public virtual Usuario Usuario { get; set; } = null!;
}
