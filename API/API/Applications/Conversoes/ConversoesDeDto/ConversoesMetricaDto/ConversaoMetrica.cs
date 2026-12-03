using API.Domains;
using API.DTOs.ListarMetricaDto;
using API.DTOs.MetricaDto;

namespace API.Applications.Conversoes.ConversoesDeDto.ConversoesMetricaDto
{
    public class ConversaoMetrica
    {
        public static ListarMetricaDto ConverterParaDto(FuncionarioMetrica m) => new()
        {
            UsuarioId = m.UsuarioId,
            PeriodoInicio = m.PeriodoInicio,
            PeriodoFim = m.PeriodoFim,
            NotaQuantidade = m.NotaQuantidade,
            NotaVelocidade = m.NotaVelocidade,
            NotaQualidade = m.NotaQualidade,
            DataAtualizacao = m.DataAtualizacao,
            UltimaAtividade = m.UltimaAtividade,

            Velocidade = m.MetricaVelocidade is null ? null : new MetricaVelocidadeDto
            {
                TicketsComPrazo = m.MetricaVelocidade.TicketsComPrazo,
                TicketsConcluidosNoPrazo = m.MetricaVelocidade.TicketsConcluidosNoPrazo,
                TicketsConcluidosAtrasados = m.MetricaVelocidade.TicketsConcluidosAtrasados,
                TicketsAbertosAtrasados = m.MetricaVelocidade.TicketsAbertosAtrasados,
                DiasAtrasoAcumulados = m.MetricaVelocidade.DiasAtrasoAcumulados,
                DiasSemAtividade = m.MetricaVelocidade.DiasSemAtividade
            },

            Quantidade = m.MetricaQuantidade is null ? null : new MetricaQuantidadeDto
            {
                TicketsAtribuidos = m.MetricaQuantidade.TicketsAtribuidos,
                TicketsConcluidos = m.MetricaQuantidade.TicketsConcluidos,
                TicketsAltaConcluidos = m.MetricaQuantidade.TicketsAltaConcluidos,
                TicketsMediaConcluidos = m.MetricaQuantidade.TicketsMediaConcluidos,
                TicketsBaixaConcluidos = m.MetricaQuantidade.TicketsBaixaConcluidos,
                PontosQuantidade = m.MetricaQuantidade.PontosQuantidade
            },

            Qualidade = m.MetricaQualidade is null ? null : new MetricaQualidadeDto
            {
                QualidadeSonar = m.MetricaQualidade.QualidadeSonar,
                QualidadeManutencao = m.MetricaQualidade.QualidadeManutencao,
                QualidadeConfiabilidade = m.MetricaQualidade.QualidadeConfiabilidade,
                QualidadeSeguranca = m.MetricaQualidade.QualidadeSeguranca,
                IssuesManutencao = m.MetricaQualidade.IssuesManutencao,
                IssuesConfiabilidade = m.MetricaQualidade.IssuesConfiabilidade,
                IssuesSeguranca = m.MetricaQualidade.IssuesSeguranca,
                DataUltimaQualidadeSonar = m.MetricaQualidade.DataUltimaQualidadeSonar
            }
        };

        public static Log_FuncionarioMetrica ConverterParaHistorico(FuncionarioMetrica m)
        {
            var v = m.MetricaVelocidade;
            var q = m.MetricaQuantidade;
            var ql = m.MetricaQualidade;

            return new Log_FuncionarioMetrica
            {
                UsuarioId = m.UsuarioId,
                PeriodoInicio = m.PeriodoInicio,
                PeriodoFim = m.PeriodoFim,
                DataFechamento = DateTime.UtcNow,

                NotaQuantidade = m.NotaQuantidade,
                NotaVelocidade = m.NotaVelocidade,
                NotaQualidade = m.NotaQualidade,

                Log_MetricaQuantidade = new Log_MetricaQuantidade
                {
                    TicketsAtribuidos = q.TicketsAtribuidos,
                    TicketsConcluidos = q.TicketsConcluidos,
                    TicketsAltaConcluidos = q.TicketsAltaConcluidos,
                    TicketsMediaConcluidos = q.TicketsMediaConcluidos,
                    TicketsBaixaConcluidos = q.TicketsBaixaConcluidos,
                    PontosQuantidade = q.PontosQuantidade
                },

                Log_MetricaVelocidade = new Log_MetricaVelocidade
                {
                    TicketsComPrazo = v.TicketsComPrazo,
                    TicketsConcluidosNoPrazo = v.TicketsConcluidosNoPrazo,
                    TicketsConcluidosAtrasados = v.TicketsConcluidosAtrasados,
                    TicketsAbertosAtrasados = v.TicketsAbertosAtrasados,
                    DiasAtrasoAcumulados = v.DiasAtrasoAcumulados,
                    DiasSemAtividade = v.DiasSemAtividade
                },

                Log_MetricaQualidade = new Log_MetricaQualidade
                {
                    QualidadeSonar = ql.QualidadeSonar,
                    QualidadeManutencao = ql.QualidadeManutencao,
                    QualidadeConfiabilidade = ql.QualidadeConfiabilidade,
                    QualidadeSeguranca = ql.QualidadeSeguranca,
                    IssuesManutencao = ql.IssuesManutencao,
                    IssuesConfiabilidade = ql.IssuesConfiabilidade,
                    IssuesSeguranca = ql.IssuesSeguranca,
                    DataQualidadeSonar = ql.DataUltimaQualidadeSonar
                }
            };
        }

        public static ListarHistoricoMetricaDto ConverterHistoricoParaDto(Log_FuncionarioMetrica m) => new()
        {
            Log_MetricaId = m.Log_FuncionarioMetricaId,
            UsuarioId = m.UsuarioId,
            PeriodoInicio = m.PeriodoInicio,
            PeriodoFim = m.PeriodoFim,
            DataFechamento = m.DataFechamento,
            NotaQuantidade = m.NotaQuantidade,
            NotaVelocidade = m.NotaVelocidade,
            NotaQualidade = m.NotaQualidade,

            Velocidade = m.Log_MetricaVelocidade is null ? null : new MetricaVelocidadeDto
            {
                TicketsComPrazo = m.Log_MetricaVelocidade.TicketsComPrazo,
                TicketsConcluidosNoPrazo = m.Log_MetricaVelocidade.TicketsConcluidosNoPrazo,
                TicketsConcluidosAtrasados = m.Log_MetricaVelocidade.TicketsConcluidosAtrasados,
                TicketsAbertosAtrasados = m.Log_MetricaVelocidade.TicketsAbertosAtrasados,
                DiasAtrasoAcumulados = m.Log_MetricaVelocidade.DiasAtrasoAcumulados,
                DiasSemAtividade = m.Log_MetricaVelocidade.DiasSemAtividade
            },

            Quantidade = m.Log_MetricaQuantidade is null ? null : new MetricaQuantidadeDto
            {
                TicketsAtribuidos = m.Log_MetricaQuantidade.TicketsAtribuidos,
                TicketsConcluidos = m.Log_MetricaQuantidade.TicketsConcluidos,
                TicketsAltaConcluidos = m.Log_MetricaQuantidade.TicketsAltaConcluidos,
                TicketsMediaConcluidos = m.Log_MetricaQuantidade.TicketsMediaConcluidos,
                TicketsBaixaConcluidos = m.Log_MetricaQuantidade.TicketsBaixaConcluidos,
                PontosQuantidade = m.Log_MetricaQuantidade.PontosQuantidade
            },

            Qualidade = m.Log_MetricaQualidade is null ? null : new MetricaQualidadeDto
            {
                QualidadeSonar = m.Log_MetricaQualidade.QualidadeSonar,
                QualidadeManutencao = m.Log_MetricaQualidade.QualidadeManutencao,
                QualidadeConfiabilidade = m.Log_MetricaQualidade.QualidadeConfiabilidade,
                QualidadeSeguranca = m.Log_MetricaQualidade.QualidadeSeguranca,
                IssuesManutencao = m.Log_MetricaQualidade.IssuesManutencao,
                IssuesConfiabilidade = m.Log_MetricaQualidade.IssuesConfiabilidade,
                IssuesSeguranca = m.Log_MetricaQualidade.IssuesSeguranca,
                DataUltimaQualidadeSonar = m.Log_MetricaQualidade.DataQualidadeSonar
            }
        };
    }
}
