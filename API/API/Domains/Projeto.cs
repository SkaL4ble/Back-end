using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace API.Domains;

public partial class Projeto
{
    public Guid ProjetoId { get; set; }

    public string NomeProjeto { get; set; } = null!;

    public DateTime? Prazo { get; set; }

    public Guid Autor { get; set; }

    public string? Descricao { get; set; }

    public string LinkRepositorio { get; set; } = null!;

    public bool Ativo { get; set; }

    public int StatusProjetoId { get; set; }

    public int TipoProjetoId { get; set; }

    public DateTime? DataCriacao { get; set; }

    public virtual Usuario AutorNavigation { get; set; } = null!;

    [InverseProperty(nameof(API.Domains.DocumentacaoProjeto.Projeto))]
    public virtual ICollection<DocumentacaoProjeto> DocumentacaoProjeto { get; set; } = new List<DocumentacaoProjeto>();

    public virtual ICollection<ProjetoSonar> ProjetoSonar { get; set; } = new List<ProjetoSonar>();

    public virtual ICollection<ProjetoTecnologia> ProjetoTecnologia { get; set; } = new List<ProjetoTecnologia>();

    public virtual StatusProjeto StatusProjeto { get; set; } = null!;

    public virtual ICollection<Ticket> Ticket { get; set; } = new List<Ticket>();

    public virtual TipoProjeto TipoProjeto { get; set; } = null!;

    public virtual ICollection<UsuarioProjetoTecnologia> UsuarioProjetoTecnologia { get; set; } = new List<UsuarioProjetoTecnologia>();

    public virtual ICollection<Usuario> Usuario { get; set; } = new List<Usuario>();
}
