using API.Domains;
using API.DTOs.ListarMetricaDto;
using API.DTOs.MetricaDto;

namespace API.Applications.Conversoes.ConversoesDeDto
{
    public class ConversaoMetrica
    {
        public static Log_FuncionarioMetrica ConverterParaHistorico(FuncionarioMetrica metrica)
        {
            return new Log_FuncionarioMetrica
            {
                UsuarioId = metrica.UsuarioId,

                PeriodoInicio = metrica.PeriodoInicio,
                PeriodoFim = metrica.PeriodoFim,

                NotaQuantidade = metrica.NotaQuantidade,
                NotaVelocidade = metrica.NotaVelocidade,
                NotaQualidade = metrica.QualidadeSonar,

                TicketsAtribuidos =
                    metrica.TicketsAtribuidos,

                TicketsConcluidos =
                    metrica.TicketsConcluidos,

                TicketsAltaConcluidos =
                    metrica.TicketsAltaConcluidos,

                TicketsMediaConcluidos =
                    metrica.TicketsMediaConcluidos,

                TicketsBaixaConcluidos =
                    metrica.TicketsBaixaConcluidos,

                PontosQuantidade =
                    metrica.PontosQuantidade,

                TicketsComPrazo =
                    metrica.TicketsComPrazo,

                TicketsConcluidosNoPrazo =
                    metrica.TicketsConcluidosNoPrazo,

                TicketsConcluidosAtrasados =
                    metrica.TicketsConcluidosAtrasados,

                TicketsAbertosAtrasados =
                    metrica.TicketsAbertosAtrasados,

                DiasAtrasoAcumulados =
                    metrica.DiasAtrasoAcumulados,

                DiasSemAtividade =
                    metrica.DiasSemAtividade,

                QualidadeSonar =
                    metrica.QualidadeSonar,

                QualidadeManutencao =
                    metrica.QualidadeManutencao,

                QualidadeConfiabilidade =
                    metrica.QualidadeConfiabilidade,

                QualidadeSeguranca =
                    metrica.QualidadeSeguranca,

                IssuesManutencao =
                    metrica.IssuesManutencao,

                IssuesConfiabilidade =
                    metrica.IssuesConfiabilidade,

                IssuesSeguranca =
                    metrica.IssuesSeguranca,

                DataQualidadeSonar =
                    metrica.DataUltimaQualidadeSonar,

                DataFechamento = DateTime.UtcNow
            };
        }

        public static ListarMetricaDto ConverterParaDto(FuncionarioMetrica metrica)
        {
            return new ListarMetricaDto
            {
                UsuarioId = metrica.UsuarioId,
                PeriodoInicio = metrica.PeriodoInicio,
                PeriodoFim = metrica.PeriodoFim,
                NotaQuantidade = metrica.NotaQuantidade,
                NotaVelocidade = metrica.NotaVelocidade,

                QualidadeSonar = metrica.QualidadeSonar,

                TicketsAtribuidos = metrica.TicketsAtribuidos,
                TicketsConcluidos = metrica.TicketsConcluidos,

                TicketsAltaConcluidos = metrica.TicketsAltaConcluidos,
                TicketsMediaConcluidos = metrica.TicketsMediaConcluidos,
                TicketsBaixaConcluidos = metrica.TicketsBaixaConcluidos,

                PontosQuantidade = metrica.PontosQuantidade,

                TicketsComPrazo = metrica.TicketsComPrazo,
                TicketsConcluidosNoPrazo = metrica.TicketsConcluidosNoPrazo,
                TicketsConcluidosAtrasados = metrica.TicketsConcluidosAtrasados,
                TicketsAbertosAtrasados = metrica.TicketsAbertosAtrasados,

                DiasAtrasoAcumulados = metrica.DiasAtrasoAcumulados,
                DiasSemAtividade = metrica.DiasSemAtividade,

                UltimaAtividade = metrica.UltimaAtividade,

                QualidadeManutencao = metrica.QualidadeManutencao,
                QualidadeConfiabilidade = metrica.QualidadeConfiabilidade,
                QualidadeSeguranca = metrica.QualidadeSeguranca,

                IssuesManutencao = metrica.IssuesManutencao,
                IssuesConfiabilidade = metrica.IssuesConfiabilidade,
                IssuesSeguranca = metrica.IssuesSeguranca,

                DataUltimaQualidadeSonar = metrica.DataUltimaQualidadeSonar,
                DataAtualizacao = metrica.DataAtualizacao
            };
        }

        public static FuncionarioMetrica ConverterParaDomain(ListarMetricaDto metrica)
        {
            return new FuncionarioMetrica
            {
                UsuarioId = metrica.UsuarioId,
                PeriodoInicio = metrica.PeriodoInicio,
                PeriodoFim = metrica.PeriodoFim,
                NotaQuantidade = metrica.NotaQuantidade,
                NotaVelocidade = metrica.NotaVelocidade,
                QualidadeSonar = metrica.QualidadeSonar,

                TicketsAtribuidos = metrica.TicketsAtribuidos,
                TicketsConcluidos = metrica.TicketsConcluidos,

                TicketsAltaConcluidos = metrica.TicketsAltaConcluidos,
                TicketsMediaConcluidos = metrica.TicketsMediaConcluidos,
                TicketsBaixaConcluidos = metrica.TicketsBaixaConcluidos,

                PontosQuantidade = metrica.PontosQuantidade,

                TicketsComPrazo = metrica.TicketsComPrazo,
                TicketsConcluidosNoPrazo = metrica.TicketsConcluidosNoPrazo,
                TicketsConcluidosAtrasados = metrica.TicketsConcluidosAtrasados,
                TicketsAbertosAtrasados = metrica.TicketsAbertosAtrasados,

                DiasAtrasoAcumulados = metrica.DiasAtrasoAcumulados,
                DiasSemAtividade = metrica.DiasSemAtividade,

                UltimaAtividade = metrica.UltimaAtividade,

                QualidadeManutencao = metrica.QualidadeManutencao,
                QualidadeConfiabilidade = metrica.QualidadeConfiabilidade,
                QualidadeSeguranca = metrica.QualidadeSeguranca,

                IssuesManutencao = metrica.IssuesManutencao,
                IssuesConfiabilidade = metrica.IssuesConfiabilidade,
                IssuesSeguranca = metrica.IssuesSeguranca,

                DataUltimaQualidadeSonar = metrica.DataUltimaQualidadeSonar,
                DataAtualizacao = metrica.DataAtualizacao
            };
        }
    }
}
