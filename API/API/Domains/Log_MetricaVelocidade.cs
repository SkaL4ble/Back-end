using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class Log_MetricaVelocidade
{
    public long Log_MetricaVelocidadeId { get; set; }

    public int TicketsComPrazo { get; set; }

    public int TicketsConcluidosNoPrazo { get; set; }

    public int TicketsConcluidosAtrasados { get; set; }

    public int TicketsAbertosAtrasados { get; set; }

    public int DiasAtrasoAcumulados { get; set; }

    public int DiasSemAtividade { get; set; }

    public virtual ICollection<Log_FuncionarioMetrica> Log_FuncionarioMetrica { get; set; } = new List<Log_FuncionarioMetrica>();
}
