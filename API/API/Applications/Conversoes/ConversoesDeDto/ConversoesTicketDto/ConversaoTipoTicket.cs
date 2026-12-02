using API.Domains;
using API.DTOs.TipoDto.TipoTicketDto;

namespace API.Applications.Conversoes.ConversoesDeDto.ConversoesTicketDto
{
    public class ConversaoTipoTicket
    {
        public static ListarTipoTicketDto ConverterParaDto(TipoTicket tipoTicket)
        {
            return new ListarTipoTicketDto
            {
                TipoTicketId = tipoTicket.TipoTicketId,
                NomeTipoTicket = tipoTicket.NomeTipoTicket
            };
        }

        public static TipoTicket ConverterParaDomain(CriarTipoTicketDto tipoTicketDto)
        {
            return new TipoTicket
            {
                NomeTipoTicket = tipoTicketDto.NomeTipoTicket
            };
        }

        public static TipoTicket ConverterParaDomain(ListarTipoTicketDto tipoTicketDto)
        {
            return new TipoTicket
            {
                TipoTicketId = tipoTicketDto.TipoTicketId,
                NomeTipoTicket = tipoTicketDto.NomeTipoTicket
            };
        }
    }
}