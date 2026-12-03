using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class Log_MetricaQuantidade
{
    public long Log_MetricaQuantidadeId { get; set; }

    public int TicketsAtribuidos { get; set; }

    public int TicketsConcluidos { get; set; }

    public int TicketsAltaConcluidos { get; set; }

    public int TicketsMediaConcluidos { get; set; }

    public int TicketsBaixaConcluidos { get; set; }

    public decimal PontosQuantidade { get; set; }

    public virtual ICollection<Log_FuncionarioMetrica> Log_FuncionarioMetrica { get; set; } = new List<Log_FuncionarioMetrica>();
}
