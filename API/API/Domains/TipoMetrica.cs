using System;
using System.Collections.Generic;

namespace API.Domains;

public partial class TipoMetrica
{
    public int TipoMetricaId { get; set; }

    public string NomeMetrica { get; set; } = null!;
}
