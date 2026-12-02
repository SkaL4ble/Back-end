using API.Domains;

namespace API.Interfaces.ValidacaoInterfaces
{
    public interface ITokenRedefinicaoSenhaRepository
    {
        Task CadastrarAsync(TokenRedefinicaoSenha token);

        Task<TokenRedefinicaoSenha?> BuscarPorHashAsync(
            string tokenHash
        );

        Task AtualizarAsync(TokenRedefinicaoSenha token);
    }
}
