namespace API.DTOs.MetricaDto
{
    public class QuantidadeIssuesProjetoDto
    {
        public string Projeto { get; set; }
        public int Bugs { get; set; }
        public int Vulnerabilidades { get; set; }
        public int CodeSmells { get; set; }
    }
}
