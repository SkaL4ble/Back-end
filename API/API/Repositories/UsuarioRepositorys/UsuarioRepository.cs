using API.Contexts;
using API.Domains;
using API.DTOs.PaginanaoDto;
using API.DTOs.ProjetoDto;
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
            return await AplicarFiltros(UsuariosComRelacoes(), filtro).ToListAsync(cancellationToken);
        }

        public async Task<RespostaPaginadaDto<Usuario>> ListarPaginadoAsync(FiltroUsuarioDto filtro, CancellationToken cancellationToken = default)
        {
            var query = AplicarFiltros(_context.Usuario.AsNoTracking(), filtro);
            var totalItems = await query.CountAsync(cancellationToken);
            var page = Math.Max(1, filtro.Pagina);
            var pageSize = Math.Clamp(filtro.TamanhoPagina, 1, 100);
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (totalPages > 0) page = Math.Min(page, totalPages);

            var items = await query
                .OrderBy(u => u.NomeUsuario)
                .ThenBy(u => u.UsuarioId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Include(u => u.TipoUsuario)
                .Include(u => u.Cargo)
                .Include(u => u.Atuacao)
                .Include(u => u.UsuarioEmailGit)
                .Include(u => u.Projeto)
                .Include(u => u.TicketUsuario)
                .Include(u => u.TecnologiaUsuario).ThenInclude(vinculo => vinculo.Tecnologia)
                .AsSplitQuery()
                .ToListAsync(cancellationToken);

            return new RespostaPaginadaDto<Usuario> { Items = items, Page = page, PageSize = pageSize, TotalItems = totalItems, TotalPages = totalPages };
        }

        private static IQueryable<Usuario> AplicarFiltros(IQueryable<Usuario> query, FiltroUsuarioDto filtro)
        {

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

            return query;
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
