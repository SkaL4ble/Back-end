using API.Domains;
using API.DTOs.ListarMetricaDto;
using API.DTOs.MetricaDto;

namespace API.Applications.Conversoes.ConversoesDeDto.ConversoesMetricaDto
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

        public static ListarMetricaDto ConverterParaDto(
            FuncionarioMetrica historico)
        {
            return new ListarMetricaDto
            {
                UsuarioId = historico.UsuarioId,
                PeriodoInicio = historico.PeriodoInicio,
                PeriodoFim = historico.PeriodoFim,
                NotaQuantidade = historico.NotaQuantidade,
                NotaVelocidade = historico.NotaVelocidade,
                TicketsAtribuidos = historico.TicketsAtribuidos,
                TicketsConcluidos = historico.TicketsConcluidos,
                TicketsAltaConcluidos = historico.TicketsAltaConcluidos,
                TicketsMediaConcluidos = historico.TicketsMediaConcluidos,
                TicketsBaixaConcluidos = historico.TicketsBaixaConcluidos,
                PontosQuantidade = historico.PontosQuantidade,
                TicketsComPrazo = historico.TicketsComPrazo,
                TicketsConcluidosNoPrazo = historico.TicketsConcluidosNoPrazo,
                TicketsConcluidosAtrasados = historico.TicketsConcluidosAtrasados,
                TicketsAbertosAtrasados = historico.TicketsAbertosAtrasados,
                DiasAtrasoAcumulados = historico.DiasAtrasoAcumulados,
                DiasSemAtividade = historico.DiasSemAtividade,
                QualidadeSonar = historico.QualidadeSonar,
                QualidadeManutencao = historico.QualidadeManutencao,
                QualidadeConfiabilidade = historico.QualidadeConfiabilidade,
                QualidadeSeguranca = historico.QualidadeSeguranca,
                IssuesManutencao = historico.IssuesManutencao,
                IssuesConfiabilidade = historico.IssuesConfiabilidade,
                IssuesSeguranca = historico.IssuesSeguranca,
                DataUltimaQualidadeSonar = historico.DataUltimaQualidadeSonar,
                DataAtualizacao = historico.DataAtualizacao,
                UltimaAtividade = historico.UltimaAtividade
            };
        }
        public static ListarHistoricoMetricaDto ConverterHistoricoParaDto(Log_FuncionarioMetrica metrica)
        {
            return new ListarHistoricoMetricaDto
            {
                Log_MetricaId = metrica.Log_FuncionarioMetricaId,
                UsuarioId = metrica.UsuarioId,

                PeriodoInicio = metrica.PeriodoInicio,
                PeriodoFim = metrica.PeriodoFim,
                DataFechamento = metrica.DataFechamento,

                NotaQuantidade = metrica.NotaQuantidade,
                NotaVelocidade = metrica.NotaVelocidade,
                NotaQualidade = metrica.NotaQualidade,

                TicketsAtribuidos = metrica.TicketsAtribuidos,
                TicketsConcluidos = metrica.TicketsConcluidos,
                TicketsAltaConcluidos = metrica.TicketsAltaConcluidos,
                TicketsMediaConcluidos = metrica.TicketsMediaConcluidos,
                TicketsBaixaConcluidos = metrica.TicketsBaixaConcluidos,
                PontosQuantidade = metrica.PontosQuantidade,
                TicketsComPrazo = metrica.TicketsComPrazo,
                TicketsConcluidosNoPrazo = metrica.TicketsConcluidosNoPrazo,
                TicketsConcluidosAtrasados = metrica.TicketsConcluidosAtrasados,

                DiasAtrasoAcumulados = metrica.DiasAtrasoAcumulados,
                DiasSemAtividade = metrica.DiasSemAtividade,

                QualidadeSonar = metrica.QualidadeSonar,
                QualidadeManutencao = metrica.QualidadeManutencao,
                QualidadeConfiabilidade = metrica.QualidadeConfiabilidade,
                QualidadeSeguranca = metrica.QualidadeSeguranca,

                IssuesManutencao = metrica.IssuesManutencao,
                IssuesConfiabilidade = metrica.IssuesConfiabilidade,
                IssuesSeguranca = metrica.IssuesSeguranca,

                DataQualidadeSonar = metrica.DataQualidadeSonar
            };
        }
    }
}
