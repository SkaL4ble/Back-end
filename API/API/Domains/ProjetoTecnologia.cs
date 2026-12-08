using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class ProjetoTecnologia
{
    public Guid ProjetoId { get; set; }

    public int TecnologiaId { get; set; }

    public decimal? PercentualGitHub { get; set; }

    public virtual Projeto Projeto { get; set; } = null!;

    public virtual Tecnologia Tecnologia { get; set; } = null!;
}
