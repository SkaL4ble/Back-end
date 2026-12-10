using API.Contexts;
using API.Domains;
using API.Interfaces.TecnologiaInterfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Repositories.TecnologiaRepositorys
{
    public class TecnologiaRepository : ITecnologiaRepository
    {
        private readonly SkaL4bleContext _context;

        public TecnologiaRepository(SkaL4bleContext context)
        {
            _context = context;
        }

        public Task<Usuario?> BuscarUsuarioAtivoAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
            _context.Usuario.AsNoTracking()
                .FirstOrDefaultAsync(usuario => usuario.UsuarioId == usuarioId && usuario.Ativo, cancellationToken);

        public Task<Projeto?> BuscarProjetoAtivoAsync(Guid projetoId, CancellationToken cancellationToken = default) =>
            _context.Projeto.AsNoTracking()
                .FirstOrDefaultAsync(projeto => projeto.ProjetoId == projetoId && projeto.Ativo, cancellationToken);

        public Task<List<Tecnologia>> ListarTecnologiasAsync(CancellationToken cancellationToken = default) =>
            _context.Tecnologia.AsNoTracking().OrderBy(tecnologia => tecnologia.NomeTecnologia).ToListAsync(cancellationToken);

        public async Task SalvarPercentuaisDoUsuarioAsync(
            Guid usuarioId,
            IReadOnlyDictionary<int, decimal> percentuais,
            CancellationToken cancellationToken = default)
        {
            var existentes = await _context.TecnologiaUsuario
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

                _context.TecnologiaUsuario.Add(new TecnologiaUsuario
                {
                    UsuarioId = usuarioId,
                    TecnologiaId = tecnologiaId,
                    PercentualGitHub = percentual
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task SalvarPercentuaisDoProjetoAsync(
            Guid projetoId,
            IReadOnlyDictionary<int, decimal> percentuais,
            CancellationToken cancellationToken = default)
        {
            var existentes = await _context.ProjetoTecnologia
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

                _context.ProjetoTecnologia.Add(new ProjetoTecnologia
                {
                    ProjetoId = projetoId,
                    TecnologiaId = tecnologiaId,
                    PercentualGitHub = percentual
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        public bool NomeTecnologiaExiste(string nome)
        {
            return _context.Tecnologia.Any(t => t.NomeTecnologia == nome);
        }

        public bool PossuiVinculos(int id)
        {
            return _context.Tecnologia.Any(t =>
                t.TecnologiaId == id &&
                (t.TecnologiaUsuario.Any()));
        }

        public void Adicionar(Tecnologia tecnologia)
        {
            _context.Tecnologia.Add(tecnologia);
            _context.SaveChanges();
        }

        public void Atualizar(int id, Tecnologia tecnologia)
        {
            Tecnologia? tecnologiaBanco = _context.Tecnologia.Find(id);

            if (tecnologiaBanco is null)
                return;

            tecnologiaBanco.NomeTecnologia = tecnologia.NomeTecnologia;
            _context.SaveChanges();
        }

        public void Deletar(int id)
        {
            Tecnologia? tecnologiaBanco = _context.Tecnologia.Find(id);

            if (tecnologiaBanco is null)
                return;

            _context.Tecnologia.Remove(tecnologiaBanco);
            _context.SaveChanges();
        }
    }
}