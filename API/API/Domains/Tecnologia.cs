using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class Tecnologia
{
    public int TecnologiaId { get; set; }

    public string NomeTecnologia { get; set; } = null!;

    public virtual ICollection<TecnologiaUsuario> TecnologiaUsuario { get; set; } = new List<TecnologiaUsuario>();

    public virtual ICollection<Projeto> Projeto { get; set; } = new List<Projeto>();
}
