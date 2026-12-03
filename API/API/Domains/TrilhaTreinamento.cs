using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class TrilhaTreinamento
{
    public int TrilhaTreinamentoId { get; set; }

    public string NomeTrilha { get; set; } = null!;

    public string? Descricao { get; set; }

    public int Nivel { get; set; }

    public bool Ativa { get; set; }

    public virtual ICollection<TrilhaTreinamentoTecnologia> TrilhaTreinamentoTecnologia { get; set; } = new List<TrilhaTreinamentoTecnologia>();

    public virtual ICollection<TrilhaTreinamentoTipoTicket> TrilhaTreinamentoTipoTicket { get; set; } = new List<TrilhaTreinamentoTipoTicket>();
}
