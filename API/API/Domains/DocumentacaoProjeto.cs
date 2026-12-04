using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace API.Domains;

public partial class DocumentacaoProjeto
{
    public int DocumentacaoId { get; set; }

    public string LinkDocumentacao { get; set; } = null!;

    [ForeignKey(nameof(Projeto))]
    public Guid ProjetoId { get; set; }

    public virtual Projeto Projeto { get; set; } = null!;
}
