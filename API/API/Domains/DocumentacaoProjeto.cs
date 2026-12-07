using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class DocumentacaoProjeto
{
    public int DocumentacaoId { get; set; }

    public string LinkDocumentacao { get; set; } = null!;

    public Guid ProjetoId { get; set; }

    public virtual Projeto Projeto { get; set; } = null!;
}
