using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class EmailGit
{
    public int UsuarioEmailGitId { get; set; }

    public Guid UsuarioId { get; set; }

    public string EmailGithub { get; set; } = null!;

    public string NomeGit { get; set; } = null!;

    public bool Ativo { get; set; }

    public virtual Usuario Usuario { get; set; } = null!;
}
