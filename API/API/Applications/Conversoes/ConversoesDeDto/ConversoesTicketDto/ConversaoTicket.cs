using API.Domains;
using API.DTOs.TicketDto;

namespace API.Applications.Conversoes.ConversoesDeDto.ConversoesTicketDto
{
    public class ConversaoTicket
    {
        public static ListarTicketDto ConverterParaDto(Ticket ticket)
        {
            return new ListarTicketDto
            {
                TicketId = ticket.TicketId,
                NomeTicket = ticket.NomeTicket,
                Descricao = ticket.Descricao,
                Ativo = ticket.Ativo,
                Prioridade = ticket.Prioridade,

                DataCriacao = ticket.DataCriacao,
                DataPrazo = ticket.DataPrazo,
                DataEntrega = ticket.DataEntrega,

                UsuarioResponsavel = ticket.UsuarioResponsavel,
                NomeUsuarioResponsavel = ticket.UsuarioResponsavelNavigation?.NomeUsuario,

                Colaboradores = ticket.TicketUsuario.Select(tu => new ColaboradorTicketDto
                {
                    UsuarioId = tu.UsuarioId,
                    NomeUsuario = tu.Usuario.NomeUsuario
                }).ToList(),

                ProjetoId = ticket.ProjetoId,
                NomeProjeto = ticket.Projeto?.NomeProjeto ?? string.Empty,

                TipoTicketId = ticket.TipoTicketId,
                NomeTipoTicket = ticket.TipoTicket?.NomeTipoTicket ?? string.Empty,
                StatusTicketId = ticket.StatusTicketId,
                NomeStatusTicket = ticket.StatusTicket?.NomeStatusTicket ?? string.Empty,

                TransferenciaParaUsuarioId = ticket.TransferenciaParaUsuarioId,
                NomeTransferenciaParaUsuario = ticket.TransferenciaParaUsuarioNavigation?.NomeUsuario,
                TransferenciaMotivo = ticket.TransferenciaMotivo,
                TransferenciaSolicitadaEm = ticket.TransferenciaSolicitadaEm
            };
        }

        public static Ticket ConverterParaDomain(CriarTicketDto ticketDto)
        {
            return new Ticket
            {
                NomeTicket = ticketDto.NomeTicket,
                Descricao = ticketDto.Descricao,
                Prioridade = ticketDto.Prioridade,
                DataPrazo = ticketDto.DataPrazo,
                Ativo = true,
                UsuarioResponsavel = ticketDto.UsuarioResponsavel,
                ProjetoId = ticketDto.ProjetoId,
                TipoTicketId = ticketDto.TipoTicketId,
                StatusTicketId = ticketDto.StatusTicketId
            };
        }

        public static void AplicarAtualizacao(Ticket ticket, AtualizarTicketDto ticketDto)
        {
            ticket.NomeTicket = ticketDto.NomeTicket;
            ticket.Descricao = string.IsNullOrWhiteSpace(ticketDto.Descricao)
                ? null
                : ticketDto.Descricao.Trim();
            ticket.Prioridade = ticketDto.Prioridade;
            ticket.DataPrazo = ticketDto.DataPrazo;
            ticket.DataEntrega = ticketDto.DataEntrega;
            ticket.UsuarioResponsavel = ticketDto.UsuarioResponsavel;
            ticket.ProjetoId = ticketDto.ProjetoId;
            ticket.TipoTicketId = ticketDto.TipoTicketId;
            ticket.StatusTicketId = ticketDto.StatusTicketId;
        }
    }
}