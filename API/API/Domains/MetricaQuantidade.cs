using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class MetricaQuantidade
{
    public Guid UsuarioId { get; set; }

    public DateTime PeriodoInicio { get; set; }

    public DateTime PeriodoFim { get; set; }

    public int TicketsAtribuidos { get; set; }

    public int TicketsConcluidos { get; set; }

    public int TicketsAltaConcluidos { get; set; }

    public int TicketsMediaConcluidos { get; set; }

    public int TicketsBaixaConcluidos { get; set; }

    public decimal PontosQuantidade { get; set; }

    public decimal NotaQuantidade { get; set; }

    public DateTime DataAtualizacao { get; set; }

    public virtual Usuario Usuario { get; set; } = null!;
}
