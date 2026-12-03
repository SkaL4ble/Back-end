namespace API.DTOs.TicketDto
{
    public class ListarStatusTicketDto
    {
        public int StatusTicketId { get; set; }
        public string NomeStatusTicket { get; set; } = null!;
    }
}