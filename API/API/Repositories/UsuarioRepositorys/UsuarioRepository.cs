using API.Contexts;
using API.Domains;
using API.DTOs.UsuarioDto;
using API.Interfaces.UsuarioInterfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Repositories.UsuarioRepositorys
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly SkaL4bleContext _context;

        public UsuarioRepository(SkaL4bleContext context)
        {
            _context = context;
        }

        private IQueryable<Usuario> UsuariosComRelacoes()
        {
            return _context.Usuario
                .Include(u => u.TipoUsuario)
                .Include(u => u.Cargo)
                .Include(u => u.Atuacao)
                .Include(u => u.UsuarioEmailGit)
                .Include(u => u.Projeto)
                .Include(u => u.TicketUsuario)
                .Include(u => u.TecnologiaUsuario)
                    .ThenInclude(vinculo => vinculo.Tecnologia)
                .AsNoTracking();
        }

        public async Task<List<Usuario>> ListarAsync(FiltroUsuarioDto filtro, CancellationToken cancellationToken = default)
        {
            var query = UsuariosComRelacoes();

            if (filtro.AtuacaoIds?.Count > 0)
            {
                query = query.Where(u => filtro.AtuacaoIds!.Contains(u.AtuacaoId));
            }

            if (filtro.CargoIds?.Count > 0)
            {
                query = query.Where(u => filtro.CargoIds.Contains(u.CargoId));
            }

            if (filtro.TipoUsuarioId.HasValue)
            {
                query = query.Where(u => u.TipoUsuarioId == filtro.TipoUsuarioId.Value);
            }

            if (filtro.ProjetosIds?.Count > 0)
            {
                query = query.Where(u => u.Projeto
                    .Any(p => filtro.ProjetosIds.Contains(p.ProjetoId)));
            }

            if (filtro.TecnologiasIds?.Count > 0)
            {
                query = query.Where(u => u.TecnologiaUsuario
                    .Any(t => filtro.TecnologiasIds.Contains(t.TecnologiaId)));
            }

            return await query.ToListAsync(cancellationToken);
        }

        //public async Task<List<UsuarioEmailGit>> ListarEmailsGit(Guid usuarioId, CancellationToken cancellationToken = default)
        //{
        //    return 
        //}

        public async Task<Usuario?> BuscarPorIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Usuario.Include(u => u.TipoUsuario)
        .Include(u => u.Cargo)
        .Include(u => u.Atuacao)
        .Include(u => u.UsuarioEmailGit)
        .Include(u => u.Projeto)
        .Include(u => u.TicketUsuario)
        .Include(u => u.TecnologiaUsuario)
            .ThenInclude(vinculo => vinculo.Tecnologia)
        .AsNoTracking()
        .FirstOrDefaultAsync(
            u => u.UsuarioId == id,
            cancellationToken);
        }

        public async Task CadastrarAsync(Usuario usuario, CancellationToken cancellationToken = default)
        {
            await _context.Usuario.AddAsync(usuario, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task AtualizarAsync(Usuario usuario, Guid id, CancellationToken cancellationToken = default)
        {
            if (usuario == null)
            {
                return;
            }

            Usuario? usuarioBanco = await _context.Usuario.FindAsync(new object[] { id }, cancellationToken);
            if (usuarioBanco == null)
            {
                return;
            }

            _context.Entry(usuarioBanco).CurrentValues.SetValues(usuario);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<Usuario?> BuscarEmailAsync(string email, CancellationToken cancellationToken = default)
        {
            return await _context.Usuario
                .Include(u => u.TipoUsuario)
                .SingleOrDefaultAsync(u => u.EmailPessoal == email, cancellationToken);
        }

        public async Task<Usuario?> BuscarEmailGitHubAsync(string email, CancellationToken cancellationToken = default)
        {
            var emailNormalizado = email.Trim().ToLower();

            return await _context.Usuario
    .Include(u => u.TipoUsuario)
    .Include(u => u.UsuarioEmailGit)
    .SingleOrDefaultAsync(u =>
        u.Ativo &&
        (u.EmailPessoal.ToLower() == emailNormalizado ||
         (u.EmailGitPrincipal != null && u.EmailGitPrincipal.ToLower() == emailNormalizado)),
        cancellationToken);
        }

        public async Task<bool> AtualizarSenhaAsync(Guid id, byte[] senha, CancellationToken cancellationToken = default)
        {
            Usuario? usuario = await _context.Usuario.FindAsync(new object[] { id }, cancellationToken);

            if (usuario is null)
            {
                return false;
            }

            usuario.Senha = senha;
            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task InativarAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Usuario? usuario = await _context.Usuario.FindAsync(new object[] { id }, cancellationToken);
            if (usuario == null)
            {
                return;
            }

            usuario.Ativo = false;
            await _context.SaveChangesAsync(cancellationToken);
        }

        //======================== VALIDACOES ===========================

        public async Task<bool> EmailExistenteAsync(string email, Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Usuario
                .AsNoTracking()
                .AnyAsync(u => u.EmailPessoal.ToLower() == email.ToLower() && u.UsuarioId != id, cancellationToken);
        }

        public async Task<bool> EmailGitExistenteAsync(string email, Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.UsuarioEmailGit
                .AsNoTracking()
                .AnyAsync(u => u.EmailGit.ToLower() == email.ToLower() && u.UsuarioId != id, cancellationToken);
        }
    }
}
