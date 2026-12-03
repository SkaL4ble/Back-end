using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class MetricaVelocidade
{
    public Guid UsuarioId { get; set; }

    public int TicketsComPrazo { get; set; }

    public int TicketsConcluidosNoPrazo { get; set; }

    public int TicketsConcluidosAtrasados { get; set; }

    public int TicketsAbertosAtrasados { get; set; }

    public int DiasAtrasoAcumulados { get; set; }

    public int DiasSemAtividade { get; set; }

    public virtual ICollection<FuncionarioMetrica> FuncionarioMetrica { get; set; } = new List<FuncionarioMetrica>();

    public virtual Usuario Usuario { get; set; } = null!;
}
