using API.Domains;

namespace API.Interfaces.TecnologiaInterfaces
{
    public interface ITecnologiaRepository
    {
        public Task<Usuario?> BuscarUsuarioAtivoAsync(Guid usuarioId, CancellationToken cancellationToken = default);

        public Task<Projeto?> BuscarProjetoAtivoAsync(Guid projetoId, CancellationToken cancellationToken = default);

        public Task<List<Tecnologia>> ListarTecnologiasAsync(CancellationToken cancellationToken = default);

        public Task SalvarPercentuaisDoUsuarioAsync(Guid usuarioId, IReadOnlyDictionary<int, decimal> percentuais, CancellationToken cancellationToken = default);

        public Task SalvarPercentuaisDoProjetoAsync(Guid projetoId, IReadOnlyDictionary<int, decimal> percentuais, CancellationToken cancellationToken = default);
        bool NomeTecnologiaExiste(string nome);
        bool PossuiVinculos(int id);
    }
}