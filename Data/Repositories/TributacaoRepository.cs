using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Tributacao;
using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class TributacaoRepository : ITributacaoRepository
    {
        private readonly AppDbContext _db;
        public TributacaoRepository(AppDbContext db) => _db = db;

        public Task<EmpresaTributacaoInfo?> GetEmpresaAsync(CancellationToken ct) =>
            _db.Empresas.AsNoTracking()
                .OrderBy(e => e.IdEmpresa)
                .Select(e => new EmpresaTributacaoInfo(e.IdEmpresa, e.Regime, e.AliquotaRecIcms))
                .FirstOrDefaultAsync(ct);

        public Task<List<TributacaoExcecaoProduto>> ListExcecoesAtivasAsync(CancellationToken ct) =>
            _db.TributacaoExcecoesProduto.AsNoTracking().Where(x => x.Ativo).OrderBy(x => x.CodigoProduto).ToListAsync(ct);

        public Task<List<TributacaoMva>> ListMvaAtivasAsync(string? uf, CancellationToken ct)
        {
            var q = _db.TributacaoMvas.AsNoTracking().Where(x => x.Ativo);
            if (!string.IsNullOrWhiteSpace(uf)) q = q.Where(x => x.Uf == uf);
            return q.OrderBy(x => x.Uf).ThenBy(x => x.Ncm).ToListAsync(ct);
        }

        public Task<List<ProdutoTributacaoInfo>> GetProdutosAsync(IEnumerable<int> ids, CancellationToken ct)
        {
            var lista = ids.Distinct().ToList();
            return _db.Set<Produto>().AsNoTracking()
                .Where(p => lista.Contains(p.IdProduto))
                .Select(p => new ProdutoTributacaoInfo(p.IdProduto, p.Codigo, p.Descricao, p.Ncm, p.CstIcms, p.CstIpi))
                .ToListAsync(ct);
        }

        public async Task<DestinatarioTributacaoInfo?> GetDestinatarioAsync(string? tipo, int? id, CancellationToken ct)
        {
            if (!id.HasValue) return null;

            if (string.Equals(tipo ?? "C", "F", StringComparison.OrdinalIgnoreCase))
            {
                var f = await (from x in _db.Fornecedores.AsNoTracking()
                               where x.IdFornecedor == id.Value
                               join m in _db.Municipios.AsNoTracking() on x.IdMunicipio equals m.IdMunicipio
                               select new { x.Cpfcnpj, m.Uf }).FirstOrDefaultAsync(ct);
                return f == null ? null : new DestinatarioTributacaoInfo(f.Cpfcnpj, f.Uf, false, false, false);
            }

            var cli = await (from c in _db.Clientes.AsNoTracking()
                             where c.IdCliente == id.Value
                             join m in _db.Municipios.AsNoTracking() on c.IdMunicipio equals m.IdMunicipio
                             select new { c.Cpf, c.Cnpj, m.Uf, c.Suframa, c.IpiBc }).FirstOrDefaultAsync(ct);
            if (cli == null) return null;

            var st = await _db.TributacaoClientesSt.AsNoTracking().AnyAsync(x => x.IdCliente == id.Value && x.Ativo, ct);
            var doc = !string.IsNullOrWhiteSpace(cli.Cnpj) ? cli.Cnpj : cli.Cpf;
            return new DestinatarioTributacaoInfo(doc, cli.Uf, !string.IsNullOrWhiteSpace(cli.Suframa), cli.IpiBc, st);
        }

        public Task<List<TributacaoExcecaoProduto>> ListExcecoesForUpdateAsync(CancellationToken ct) =>
            _db.TributacaoExcecoesProduto.ToListAsync(ct);

        public Task<List<TributacaoMva>> ListMvaForUpdateAsync(CancellationToken ct) =>
            _db.TributacaoMvas.ToListAsync(ct);

        public Task<List<TributacaoClienteSt>> ListClientesStForUpdateAsync(CancellationToken ct) =>
            _db.TributacaoClientesSt.ToListAsync(ct);

        public Task<List<ClienteStInfo>> ListClientesStAtivosAsync(CancellationToken ct) =>
            (from st in _db.TributacaoClientesSt.AsNoTracking()
             where st.Ativo
             join c in _db.Clientes.AsNoTracking() on st.IdCliente equals c.IdCliente into cs
             from c in cs.DefaultIfEmpty()
             orderby st.IdCliente
             select new ClienteStInfo(st.IdCliente, c == null ? string.Empty : c.Nome))
            .ToListAsync(ct);

        public void Add<T>(T entity) where T : class => _db.Add(entity);

        public Task SaveAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
    }
}
