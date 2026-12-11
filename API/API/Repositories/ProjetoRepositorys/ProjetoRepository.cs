using API.Contexts;
using API.Domains;
using API.DTOs.PaginanaoDto;
using API.DTOs.ProjetoDto;
using API.Interfaces.ProjetoInterfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace API.Repositories.ProjetoRepositorys;

public class ProjetoRepository : IProjetoRepository
{
    private readonly SkaL4bleContext _context;

    public ProjetoRepository(SkaL4bleContext context)
    {
        _context = context;
    }

    // ================================= CRUD =================================
    public async Task<Projeto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Projeto
            .Include(p => p.AutorNavigation)
            .Include(p => p.TipoProjeto)
            .Include(p => p.StatusProjeto)
            .Include(p => p.ProjetoTecnologia)
                .ThenInclude(vinculo => vinculo.Tecnologia)
            .Include(p => p.Usuario)
            .Include(p => p.DocumentacaoProjeto)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.ProjetoId == id && p.Ativo, cancellationToken);
    }

    public async Task CadastrarProjetoAsync(Projeto projeto, CancellationToken cancellationToken = default)
    {
        await ResolverAssociacoesProjetoAsync(projeto, cancellationToken);
        await _context.Projeto.AddAsync(projeto, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AtualizarProjetoAsync(Guid id, Projeto projeto, CancellationToken cancellationToken = default)
    {
        var existente = await _context.Projeto
            .Include(p => p.DocumentacaoProjeto)
            .Include(p => p.ProjetoTecnologia)
            .Include(p => p.Usuario)
            .FirstOrDefaultAsync(p => p.ProjetoId == id && p.Ativo, cancellationToken)
            ?? throw new InvalidOperationException("Projeto não encontrado");

        await ResolverAssociacoesProjetoAsync(projeto, cancellationToken);

        existente.NomeProjeto = projeto.NomeProjeto;
        existente.Descricao = projeto.Descricao;
        existente.LinkRepositorio = projeto.LinkRepositorio;
        existente.StatusProjetoId = projeto.StatusProjetoId;
        existente.TipoProjetoId = projeto.TipoProjetoId;
        existente.Prazo = projeto.Prazo;

        var tecnologiaIdsNovos = projeto.ProjetoTecnologia.Select(v => v.TecnologiaId).ToHashSet();
        var associacoesRemovidas = existente.ProjetoTecnologia
            .Where(v => !tecnologiaIdsNovos.Contains(v.TecnologiaId))
            .ToList();
        foreach (var associacao in associacoesRemovidas)
        {
            existente.ProjetoTecnologia.Remove(associacao);
            _context.ProjetoTecnologia.Remove(associacao);
        }

        var tecnologiaIdsExistentes = existente.ProjetoTecnologia.Select(v => v.TecnologiaId).ToHashSet();
        foreach (var associacao in projeto.ProjetoTecnologia.Where(v => !tecnologiaIdsExistentes.Contains(v.TecnologiaId)))
        {
            associacao.ProjetoId = existente.ProjetoId;
            associacao.Projeto = existente;
            existente.ProjetoTecnologia.Add(associacao);
        }

        existente.Usuario.Clear();
        foreach (var usuario in projeto.Usuario)
            existente.Usuario.Add(usuario);

        var linksNovos = projeto.DocumentacaoProjeto
            .Select(d => d.LinkDocumentacao)
            .ToHashSet();

        var remover = existente.DocumentacaoProjeto
            .Where(d => !linksNovos.Contains(d.LinkDocumentacao))
            .ToList();
        _context.RemoveRange(remover);

        foreach (var link in linksNovos.Where(l => !existente.DocumentacaoProjeto.Any(d => d.LinkDocumentacao == l)))
            existente.DocumentacaoProjeto.Add(new DocumentacaoProjeto { LinkDocumentacao = link });

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task ResolverAssociacoesProjetoAsync(
        Projeto projeto,
        CancellationToken cancellationToken)
    {
        var tecnologiaIds = projeto.ProjetoTecnologia
            .Select(vinculo => vinculo.TecnologiaId)
            .Distinct()
            .ToList();
        var tecnologias = await _context.Tecnologia
            .Where(tecnologia => tecnologiaIds.Contains(tecnologia.TecnologiaId))
            .ToListAsync(cancellationToken);

        if (tecnologias.Count != tecnologiaIds.Count)
            throw new InvalidOperationException("Uma ou mais tecnologias não foram encontradas");

        var usuarioIds = projeto.Usuario
            .Select(usuario => usuario.UsuarioId)
            .Distinct()
            .ToList();
        var usuarios = await _context.Usuario
            .Where(usuario => usuarioIds.Contains(usuario.UsuarioId) && usuario.Ativo)
            .ToListAsync(cancellationToken);

        if (usuarios.Count != usuarioIds.Count)
            throw new InvalidOperationException("Um ou mais usuários não foram encontrados ou estão inativos");

        var tecnologiasPorId = tecnologias.ToDictionary(tecnologia => tecnologia.TecnologiaId);
        foreach (var vinculo in projeto.ProjetoTecnologia)
        {
            vinculo.ProjetoId = projeto.ProjetoId;
            vinculo.Projeto = projeto;
            vinculo.Tecnologia = tecnologiasPorId[vinculo.TecnologiaId];
        }
        projeto.Usuario = usuarios;
    }

    public async Task DeletarProjetoAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var projeto = await _context.Projeto
            .Include(p => p.Ticket)
            .FirstOrDefaultAsync(p => p.ProjetoId == id && p.Ativo, cancellationToken)
            ?? throw new InvalidOperationException("Projeto não encontrado");

        projeto.Ativo = false;
        foreach (var ticket in projeto.Ticket)
            ticket.Ativo = false;

        await _context.SaveChangesAsync(cancellationToken);
    }

    // ================================ LISTAGEM =================================
    public async Task<RespostaPaginadaDto<Projeto>> ListarProjetosAsync(FiltroProjetoDto filtro, CancellationToken cancellationToken = default)
    {
        var query = ListarAtivos();

        if (filtro.UsuarioId.HasValue)
            query = query.Where(p => p.Autor == filtro.UsuarioId.Value);

        return await PaginarProjetosAsync(query, filtro, cancellationToken);
    }

    public async Task<RespostaPaginadaDto<Projeto>> ListarProjetosDoUsuarioAsync(Guid usuarioId, FiltroProjetoDto filtro, CancellationToken cancellationToken = default)
    {
        var query = ListarAtivos()
            .Where(p => p.Autor == usuarioId ||
                p.Usuario.Any(u => u.UsuarioId == usuarioId && u.Ativo));

        return await PaginarProjetosAsync(query, filtro, cancellationToken);
    }

    private static async Task<RespostaPaginadaDto<Projeto>> PaginarProjetosAsync(
        IQueryable<Projeto> query,
        FiltroProjetoDto filtro,
        CancellationToken cancellationToken)
    {
        if (filtro.TipoId.HasValue)
            query = query.Where(p => p.TipoProjetoId == filtro.TipoId.Value);

        if (filtro.StatusId.HasValue)
            query = query.Where(p => p.StatusProjetoId == filtro.StatusId.Value);


        if (!string.IsNullOrWhiteSpace(filtro.CriadoEm))
        {
            var hoje = DateTime.UtcNow.Date;
            var dias = filtro.CriadoEm switch
            {
                "7d" => 7,
                "30d" => 30,
                "90d" => 90,
                _ => 0
            };

            if (dias > 0)
            {
                var inicio = hoje.AddDays(-dias);
                query = query.Where(p => p.DataCriacao.HasValue && p.DataCriacao.Value >= inicio && p.DataCriacao.Value < hoje.AddDays(1));
            }
            else if (filtro.CriadoEm == "mais-90d")
            {
                var limite = hoje.AddDays(-90);
                query = query.Where(p => p.DataCriacao.HasValue && p.DataCriacao.Value < limite);
            }
        }

        if (!string.IsNullOrWhiteSpace(filtro.Deadline))
        {
            var hoje = DateTime.UtcNow.Date;
            query = filtro.Deadline switch
            {
                "atrasados" => query.Where(p => p.Prazo.HasValue && p.Prazo.Value < hoje &&
                    (p.StatusProjeto == null || !p.StatusProjeto.NomeStatusProjeto.ToLower().Contains("conclu"))),
                "7d" => query.Where(p => p.Prazo.HasValue && p.Prazo.Value >= hoje && p.Prazo.Value < hoje.AddDays(8)),
                "30d" => query.Where(p => p.Prazo.HasValue && p.Prazo.Value >= hoje && p.Prazo.Value < hoje.AddDays(31)),
                "mais-30d" => query.Where(p => p.Prazo.HasValue && p.Prazo.Value >= hoje.AddDays(31)),
                _ => query
            };
        }

        var requestedPage = Math.Max(1, filtro.Pagina);
        var pageSize = Math.Clamp(filtro.TotalPagina, 1, 100);
        var totalItems = await query.CountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
        var page = totalPages == 0 ? 1 : Math.Min(requestedPage, totalPages);
        var items = totalItems == 0
            ? new List<Projeto>()
            : await query
                .OrderByDescending(p => p.DataCriacao)
                .ThenBy(p => p.ProjetoId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

        return new RespostaPaginadaDto<Projeto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = totalPages
        };
    }

    public async Task<List<Projeto>> ListarProjetosForaDoPrazoAsync(FiltroProjetoDto filtro, CancellationToken cancellationToken = default)
    {
        var query = AplicarFiltrosPrazo(filtro);
        return await query
            .Where(p => p.Prazo.HasValue && p.Prazo.Value < DateTime.UtcNow)
            .OrderByDescending(p => p.DataCriacao)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Projeto>> ListarProjetosDentroDoPrazoAsync(FiltroProjetoDto filtro, CancellationToken cancellationToken = default)
    {
        var query = AplicarFiltrosPrazo(filtro);
        return await query
            .Where(p => !p.Prazo.HasValue || p.Prazo.Value >= DateTime.UtcNow)
            .OrderByDescending(p => p.DataCriacao)
            .ToListAsync(cancellationToken);
    }

    private IQueryable<Projeto> AplicarFiltrosPrazo(FiltroProjetoDto filtro)
    {
        var query = ListarAtivos();

        if (filtro.UsuarioId.HasValue)
            query = query.Where(p => p.Autor == filtro.UsuarioId.Value);

        if (filtro.TipoId.HasValue)
            query = query.Where(p => p.TipoProjetoId == filtro.TipoId.Value);

        if (filtro.StatusId.HasValue)
            query = query.Where(p => p.StatusProjetoId == filtro.StatusId.Value);

        return query;
    }

    private IQueryable<Projeto> ListarAtivos()
    {
        return _context.Projeto
            .Include(p => p.AutorNavigation)
            .Include(p => p.TipoProjeto)
            .Include(p => p.StatusProjeto)
            .Include(p => p.ProjetoTecnologia)
                .ThenInclude(vinculo => vinculo.Tecnologia)
            .Include(p => p.Usuario)
            .Where(p => p.Ativo)
            .AsSplitQuery()
            .AsNoTracking();
    }

    // ================================ VALIDAÇÕES =================================

    public async Task<bool> NomeProjetoExisteAsync(string nome, Guid? idIgnorado = null, CancellationToken cancellationToken = default)
    {
        return await _context.Projeto.AnyAsync(p =>
            p.Ativo &&
            p.NomeProjeto == nome &&
            (!idIgnorado.HasValue || p.ProjetoId != idIgnorado.Value), cancellationToken);
    }

    public async Task<bool> LinkRepositorioExisteAsync(string linkRepositorio, Guid? idIgnorado = null, CancellationToken cancellationToken = default)
    {
        return await _context.Projeto.AnyAsync(p =>
            p.LinkRepositorio == linkRepositorio &&
            (!idIgnorado.HasValue || p.ProjetoId != idIgnorado.Value), cancellationToken);
    }

    public async Task AtualizarColaboradoresAsync(Guid projetoId, IEnumerable<Guid?> usuariosIds, CancellationToken cancellationToken = default)
    {
        var projeto = await _context.Projeto
            .Include(p => p.Usuario)
            .FirstOrDefaultAsync(p => p.ProjetoId == projetoId && p.Ativo, cancellationToken)
            ?? throw new InvalidOperationException("Projeto não encontrado");

        var ids = usuariosIds.Distinct().ToList();
        var usuarios = await _context.Usuario
            .Where(u => ids.Contains(u.UsuarioId) && u.Ativo)
            .ToListAsync(cancellationToken);

        if (usuarios.Count != ids.Count)
            throw new InvalidOperationException("Um dos usuários informados não foi encontrado ou está inativo");

        projeto.Usuario.Clear();
        foreach (var usuario in usuarios)
            projeto.Usuario.Add(usuario);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ProjetoPossuiColaboradoresAsync(Guid projetoId, CancellationToken cancellationToken = default)
    {
        return await _context.Projeto
            .Where(p => p.ProjetoId == projetoId)
            .SelectMany(p => p.Usuario)
            .AnyAsync(cancellationToken);
    }

    public async Task<bool> UsuarioEstaAssociadoAoProjetoPorNomeAsync(Guid usuarioId, string nomeProjeto, CancellationToken cancellationToken = default)
    {
        return await _context.Projeto.AnyAsync(p => p.Autor == usuarioId && p.NomeProjeto == nomeProjeto && p.Ativo, cancellationToken);
    }

    public async Task<bool> UsuarioEstaAssociadoAoProjetoAsync(Guid usuarioId, Guid projetoId, CancellationToken cancellationToken = default)
    {
        return await _context.Projeto.AnyAsync(p => p.ProjetoId == projetoId && p.Ativo &&
            p.Usuario.Any(u => u.UsuarioId == usuarioId), cancellationToken);
    }

    public async Task<bool> UsuarioEstaAssociadoAoProjetoPorIdAsync(Guid usuarioId, Guid projetoId, CancellationToken cancellationToken = default)
    {
        return await UsuarioEstaAssociadoAoProjetoAsync(usuarioId, projetoId, cancellationToken);
    }

    // ================================ FUNCOES =================================
    public async Task<string?> ObterLinkRepositorioPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Projeto
            .Where(p => p.ProjetoId == id && p.Ativo)
            .Select(p => p.LinkRepositorio)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AssociarUsuarioAoProjetoAsync(Guid usuarioId, Guid projetoId, CancellationToken cancellationToken = default)
    {
        var projeto = await _context.Projeto
            .Include(p => p.Usuario)
            .FirstOrDefaultAsync(p => p.ProjetoId == projetoId && p.Ativo, cancellationToken)
            ?? throw new InvalidOperationException("Projeto não encontrado");
        var usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.UsuarioId == usuarioId && u.Ativo, cancellationToken)
            ?? throw new InvalidOperationException("Usuário não encontrado ou inativo");

        if (!projeto.Usuario.Any(u => u.UsuarioId == usuarioId))
            projeto.Usuario.Add(usuario);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DesassociarUsuarioDoProjetoAsync(Guid usuarioId, Guid projetoId, CancellationToken cancellationToken = default)
    {
        var projeto = await _context.Projeto
            .Include(p => p.Usuario)
            .FirstOrDefaultAsync(p => p.ProjetoId == projetoId && p.Ativo, cancellationToken)
            ?? throw new InvalidOperationException("Projeto não encontrado");
        var usuario = projeto.Usuario.FirstOrDefault(u => u.UsuarioId == usuarioId);

        if (usuario != null)
        {
            projeto.Usuario.Remove(usuario);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<IDbContextTransaction> ObterTransacaoBancoAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Database.BeginTransactionAsync(cancellationToken);
    }
}
