namespace API.Interfaces.ValidacaoInterfaces
{
    public interface IEmailService
    {
        Task EnviarEmailRedefinicaoSenhaAsync(
            string Email,
            string Token
        );
    }
}
