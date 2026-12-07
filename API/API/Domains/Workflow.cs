using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class Workflow
{
    public int WorkflowId { get; set; }

    public string? NomeWorkflow { get; set; }

    public virtual ICollection<ProjetoSonar> ProjetoSonar { get; set; } = new List<ProjetoSonar>();
}
