using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class Tecnologia
{
    public int TecnologiaId { get; set; }

    public string NomeTecnologia { get; set; } = null!;

    public virtual ICollection<ProjetoTecnologia> ProjetoTecnologia { get; set; } = new List<ProjetoTecnologia>();

    public virtual ICollection<TecnologiaUsuario> TecnologiaUsuario { get; set; } = new List<TecnologiaUsuario>();
}
