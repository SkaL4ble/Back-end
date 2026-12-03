using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class MetricaQuantidade
{
    public Guid UsuarioId { get; set; }

    public int TicketsAtribuidos { get; set; }

    public int TicketsConcluidos { get; set; }

    public int TicketsAltaConcluidos { get; set; }

    public int TicketsMediaConcluidos { get; set; }

    public int TicketsBaixaConcluidos { get; set; }

    public decimal PontosQuantidade { get; set; }

    public virtual ICollection<FuncionarioMetrica> FuncionarioMetrica { get; set; } = new List<FuncionarioMetrica>();

    public virtual Usuario Usuario { get; set; } = null!;
}
