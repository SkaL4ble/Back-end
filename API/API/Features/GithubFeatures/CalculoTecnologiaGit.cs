using API.Domains;

namespace API.Applications.Services.GitHubServices;

public static class CalculoTecnologiaGit
{
    // Nomes canônicos: devem existir na tabela Tecnologia
    public static readonly string[] TecnologiasPadrao =
    {
        "C#", "TypeScript", "JavaScript", "SQL", "HTML", "CSS", "Python", "Java"
    };

    // Nome que o GitHub (Linguist) devolve em /languages -> nome canônico
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        // C#
        ["CSharp"] = "C#",

        // TypeScript / JavaScript
        ["TSX"] = "TypeScript",
        ["JSX"] = "JavaScript",

        // SQL
        ["TSQL"] = "SQL",
        ["T-SQL"] = "SQL",
        ["PLpgSQL"] = "SQL",
        ["PLSQL"] = "SQL",
        ["PL/SQL"] = "SQL",

        // HTML
        ["HTML5"] = "HTML",
        ["HTML+Razor"] = "HTML",   // views .cshtml
        ["Razor"] = "HTML",        // .razor

        // CSS
        ["CSS3"] = "CSS",
        ["SCSS"] = "CSS",
        ["Sass"] = "CSS",
        ["Less"] = "CSS"
    };

    // Extensão do arquivo -> nome canônico (usado na análise por commit)
    public static readonly Dictionary<string, string> TecnologiaPorExtensao = new(StringComparer.OrdinalIgnoreCase)
    {
        [".cs"] = "C#",
        [".ts"] = "TypeScript",
        [".tsx"] = "TypeScript",
        [".js"] = "JavaScript",
        [".jsx"] = "JavaScript",
        [".mjs"] = "JavaScript",
        [".cjs"] = "JavaScript",
        [".sql"] = "SQL",
        [".html"] = "HTML",
        [".htm"] = "HTML",
        [".cshtml"] = "HTML",
        [".razor"] = "HTML",
        [".css"] = "CSS",
        [".scss"] = "CSS",
        [".sass"] = "CSS",
        [".less"] = "CSS",
        [".py"] = "Python",
        [".java"] = "Java"
    };

    // Pastas e arquivos que não são código autoral e distorcem a porcentagem
    private static readonly string[] CaminhosIgnorados =
    {
        "node_modules/", "wwwroot/lib/", "vendor/", "dist/", "bin/", "obj/", "Migrations/"
    };

    public static bool DeveIgnorarArquivo(string caminho)
    {
        var c = caminho.Replace('\\', '/');
        return c.Contains(".min.", StringComparison.OrdinalIgnoreCase)
            || CaminhosIgnorados.Any(p => c.Contains(p, StringComparison.OrdinalIgnoreCase));
    }

    public static string Normalizar(string nome)
    {
        var n = nome.Trim();
        return Aliases.TryGetValue(n, out var canonico) ? canonico : n;
    }

    // Só devolve tecnologias que o GitHub realmente trouxe (bytes > 0)
    // e cujo percentual, depois de arredondado, ainda seja maior que zero.
    public static (Dictionary<int, decimal> Percentuais, List<string> Ignoradas) Calcular(
        IReadOnlyDictionary<string, long> bytesPorLinguagem,
        IEnumerable<Tecnologia> tecnologias)
    {
        var idPorNome = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in tecnologias)
            idPorNome.TryAdd(Normalizar(t.NomeTecnologia), t.TecnologiaId);

        var bytesPorId = new Dictionary<int, long>();
        var ignoradas = new List<string>();

        foreach (var (linguagem, bytes) in bytesPorLinguagem)
        {
            if (bytes <= 0)
                continue;

            if (idPorNome.TryGetValue(Normalizar(linguagem), out var id))
                bytesPorId[id] = bytesPorId.GetValueOrDefault(id) + bytes;
            else
                ignoradas.Add(linguagem);
        }

        var total = bytesPorId.Values.Sum();

        var percentuais = total == 0
            ? new Dictionary<int, decimal>()
            : bytesPorId
                .Select(x => new { x.Key, Percentual = Math.Round(x.Value * 100m / total, 2) })
                .Where(x => x.Percentual > 0)
                .ToDictionary(x => x.Key, x => x.Percentual);

        return (percentuais, ignoradas);
    }
}