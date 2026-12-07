namespace API.DTOs.TicketDto
{
    public class SolicitarTransferenciaDto
    {
        public Guid? UsuarioDestinoId { get; set; }
        public string? Motivo { get; set; }
    }
}
