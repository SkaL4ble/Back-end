using API.Contexts;
using API.Domains;
using API.Interfaces.IGitHubInterfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Repositories.GitHubRepositoryes
{
    public sealed class GitHubTecnologiaRepository(SkaL4bleContext context) : IGitHubTecnologiaRepository
    {
        public Task<Usuario?> BuscarUsuarioAtivoAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
            context.Usuario.AsNoTracking()
                .FirstOrDefaultAsync(usuario => usuario.UsuarioId == usuarioId && usuario.Ativo, cancellationToken);

        public Task<Projeto?> BuscarProjetoAtivoAsync(Guid projetoId, CancellationToken cancellationToken = default) =>
            context.Projeto.AsNoTracking()
                .FirstOrDefaultAsync(projeto => projeto.ProjetoId == projetoId && projeto.Ativo, cancellationToken);

        public Task<List<Tecnologia>> ListarTecnologiasAsync(CancellationToken cancellationToken = default) =>
            context.Tecnologia.AsNoTracking().OrderBy(tecnologia => tecnologia.NomeTecnologia).ToListAsync(cancellationToken);

        public async Task SalvarPercentuaisDoUsuarioAsync(
            Guid usuarioId,
            IReadOnlyDictionary<int, decimal> percentuais,
            CancellationToken cancellationToken = default)
        {
            var existentes = await context.TecnologiaUsuario
                .Where(vinculo => vinculo.UsuarioId == usuarioId)
                .ToListAsync(cancellationToken);

            foreach (var vinculo in existentes)
                vinculo.PercentualGitHub = null;

            foreach (var (tecnologiaId, percentual) in percentuais)
            {
                var existente = existentes.FirstOrDefault(vinculo => vinculo.TecnologiaId == tecnologiaId);
                if (existente is not null)
                {
                    existente.PercentualGitHub = percentual;
                    continue;
                }

                context.TecnologiaUsuario.Add(new TecnologiaUsuario
                {
                    UsuarioId = usuarioId,
                    TecnologiaId = tecnologiaId,
                    PercentualGitHub = percentual
                });
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        public async Task SalvarPercentuaisDoProjetoAsync(
            Guid projetoId,
            IReadOnlyDictionary<int, decimal> percentuais,
            CancellationToken cancellationToken = default)
        {
            var existentes = await context.ProjetoTecnologia
                .Where(vinculo => vinculo.ProjetoId == projetoId)
                .ToListAsync(cancellationToken);

            foreach (var vinculo in existentes)
                vinculo.PercentualGitHub = null;

            foreach (var (tecnologiaId, percentual) in percentuais)
            {
                var existente = existentes.FirstOrDefault(vinculo => vinculo.TecnologiaId == tecnologiaId);
                if (existente is not null)
                {
                    existente.PercentualGitHub = percentual;
                    continue;
                }

                context.ProjetoTecnologia.Add(new ProjetoTecnologia
                {
                    ProjetoId = projetoId,
                    TecnologiaId = tecnologiaId,
                    PercentualGitHub = percentual
                });
            }

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}