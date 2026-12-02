namespace API.Interfaces.Validacao
{
    public interface IEmailService
    {
        Task EnviarEmailRedefinicaoSenhaAsync(
            string Email,
            string Token
        );
    }
}
