using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class Ticket
{
    public int TicketId { get; set; }

    public string NomeTicket { get; set; } = null!;

    public string? Descricao { get; set; }

    public int Prioridade { get; set; }

    public DateTime DataCriacao { get; set; }

    public DateTime? DataPrazo { get; set; }

    public DateTime? DataEntrega { get; set; }

    public bool Ativo { get; set; }

    public Guid? UsuarioResponsavel { get; set; }

    public Guid ProjetoId { get; set; }

    public int TipoTicketId { get; set; }

    public int StatusTicketId { get; set; }

    public int ExperienciaGamificacao { get; set; }

    public decimal PontuacaoGamificacao { get; set; }

    public bool GamificacaoAplicada { get; set; }

    public Guid? TransferenciaParaUsuarioId { get; set; }

    public string? TransferenciaMotivo { get; set; }

    public int? TransferenciaStatusAnteriorId { get; set; }

    public DateTime? TransferenciaSolicitadaEm { get; set; }

    public virtual Projeto Projeto { get; set; } = null!;

    public virtual StatusTicket StatusTicket { get; set; } = null!;

    public virtual ICollection<TicketUsuario> TicketUsuario { get; set; } = new List<TicketUsuario>();

    public virtual TipoTicket TipoTicket { get; set; } = null!;

    public virtual Usuario? TransferenciaParaUsuario { get; set; }

    public virtual StatusTicket? TransferenciaStatusAnterior { get; set; }

    public virtual Usuario? UsuarioResponsavelNavigation { get; set; }
}
