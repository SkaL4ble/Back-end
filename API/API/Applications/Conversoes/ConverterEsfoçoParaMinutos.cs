using System.Globalization;

namespace API.Applications.Conversoes
{
    public class ConverterEsfoçoParaMinutos
    {
        public static int ConverterEsforcoParaMinutos(string? esforco)
        {
            if (string.IsNullOrWhiteSpace(esforco))
                return 0;

            var valor = esforco.Trim().ToLowerInvariant();

            if (valor.EndsWith("min") &&
                decimal.TryParse(
                    valor[..^3].Trim(),
                    NumberStyles.Any,
                    CultureInfo.InvariantCulture,
                    out var minutos))
            {
                return (int)Math.Round(minutos);
            }

            if (valor.EndsWith("h") &&
                decimal.TryParse(
                    valor[..^1].Trim(),
                    NumberStyles.Any,
                    CultureInfo.InvariantCulture,
                    out var horas))
            {
                return (int)Math.Round(horas * 60m);
            }

            if (valor.EndsWith("d") &&
                decimal.TryParse(
                    valor[..^1].Trim(),
                    NumberStyles.Any,
                    CultureInfo.InvariantCulture,
                    out var dias))
            {
                // Um dia de trabalho do SonarQube equivale a 8 horas.
                return (int)Math.Round(dias * 8m * 60m);
            }

            return 0;
        }
    }
}
