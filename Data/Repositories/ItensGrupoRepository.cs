using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    /// <summary>
    /// Relatorios por item/grupo de produto. Regra de "item de NF de venda" = a mesma do FechamentoNotaRepository
    /// (e do ReceberGeradorService): NF Status = AUTORIZADA (legado status 'N'), TipoMovimento = SAIDA e
    /// Cfop.Venda = 'S' (legado nt.venda='S'). Valor do item = ValorProduto - ValorDesconto (legado SUM(total - desconto)).
    /// Grupo do produto = SUBSTRING(Codigo, 4, 3) (legado SUBSTRING(p.codigo,4,3); codigo no formato 99.999.999.99.99).
    /// </summary>
    public class ItensGrupoRepository : IItensGrupoRepository
    {
        private readonly AppDbContext _db;

        public ItensGrupoRepository(AppDbContext db) => _db = db;

        // Classe com inicializador (e nao record posicional): o EF Core nao traduz construtor com parametros
        // quando a projecao e reutilizada em GroupBy.
        private sealed class LinhaVenda
        {
            public int IdProduto { get; set; }
            public string Codigo { get; set; } = "";
            public string Descricao { get; set; } = "";
            public long IdNotaFiscal { get; set; }
            public long NumeroNota { get; set; }
            public DateOnly DataEmissao { get; set; }
            public int? IdDestinatario { get; set; }
            public decimal Quantidade { get; set; }
            public decimal Total { get; set; }
        }

        private IQueryable<LinhaVenda> ItensVenda(ItensGrupoFiltroDto f)
        {
            var notas = _db.NotaFiscals.AsNoTracking()
                .Where(n => n.Status == "AUTORIZADA" && (n.TipoMovimento == "SAIDA" || n.TipoMovimento == "S"));
            if (f.DataInicio.HasValue)
            {
                var ini = DateOnly.FromDateTime(f.DataInicio.Value);
                notas = notas.Where(n => n.DataEmissao >= ini);
            }
            if (f.DataFim.HasValue)
            {
                var fim = DateOnly.FromDateTime(f.DataFim.Value);
                notas = notas.Where(n => n.DataEmissao <= fim);
            }

            var q = from i in _db.NotaFiscalItems.AsNoTracking()
                    join n in notas on i.IdNotaFiscal equals n.IdNotaFiscal
                    join cf in _db.Cfops.AsNoTracking() on n.IdNaturezaOperacao equals cf.IdCfop
                    join p in _db.Produtos.AsNoTracking() on i.IdProduto equals p.IdProduto
                    where cf.Venda == "S"
                    select new LinhaVenda
                    {
                        IdProduto = p.IdProduto, Codigo = p.Codigo, Descricao = p.Descricao,
                        IdNotaFiscal = n.IdNotaFiscal, NumeroNota = n.NumeroNota, DataEmissao = n.DataEmissao,
                        IdDestinatario = n.IdDestinatario, Quantidade = i.Quantidade, Total = i.ValorProduto - i.ValorDesconto
                    };
            return q;
        }

        public async Task<List<FechamentoItemSinteticoDto>> GetFechamentoItemSinteticoAsync(ItensGrupoFiltroDto f, CancellationToken ct)
        {
            var q = ItensVenda(f);
            if (f.IdProduto.HasValue) q = q.Where(x => x.IdProduto == f.IdProduto.Value);
            return await q.GroupBy(x => new { x.IdProduto, x.Codigo, x.Descricao })
                .Select(g => new FechamentoItemSinteticoDto
                {
                    IdProduto = g.Key.IdProduto,
                    Codigo = g.Key.Codigo,
                    Descricao = g.Key.Descricao,
                    Quantidade = g.Sum(x => x.Quantidade),
                    Total = g.Sum(x => x.Total)
                })
                .OrderBy(x => x.Codigo)
                .ToListAsync(ct);
        }

        public async Task<List<FechamentoItemAnaliticoDto>> GetFechamentoItemAnaliticoAsync(ItensGrupoFiltroDto f, CancellationToken ct)
        {
            var q = ItensVenda(f);
            if (f.IdProduto.HasValue) q = q.Where(x => x.IdProduto == f.IdProduto.Value);
            return await (from x in q
                          join c in _db.Clientes.AsNoTracking() on x.IdDestinatario equals (int?)c.IdCliente into cj
                          from c in cj.DefaultIfEmpty()
                          orderby x.Codigo, x.NumeroNota
                          select new FechamentoItemAnaliticoDto
                          {
                              IdProduto = x.IdProduto,
                              Codigo = x.Codigo,
                              Descricao = x.Descricao,
                              NumeroNota = x.NumeroNota,
                              DataEmissao = x.DataEmissao,
                              IdCliente = c == null ? null : c.IdCliente,
                              Cliente = c == null ? "" : (c.Nome != "" ? c.Nome : c.Fantasia),
                              Quantidade = x.Quantidade,
                              Total = x.Total
                          }).ToListAsync(ct);
        }

        /// <summary>Legado: LIKE grupo% sobre SUBSTRING(codigo,4,3), agrupado por produto, ordenado pelo grupo.</summary>
        public async Task<List<FechamentoGrupoItemDto>> GetFechamentoGrupoAsync(ItensGrupoFiltroDto f, CancellationToken ct)
        {
            var q = ItensVenda(f);
            var grupo = f.Grupo?.Trim();
            if (!string.IsNullOrEmpty(grupo))
                q = q.Where(x => x.Codigo.Substring(3, 3).StartsWith(grupo));
            return await q.GroupBy(x => new { x.IdProduto, x.Codigo, x.Descricao })
                .Select(g => new FechamentoGrupoItemDto
                {
                    Grupo = g.Key.Codigo.Substring(3, 3),
                    IdProduto = g.Key.IdProduto,
                    Codigo = g.Key.Codigo,
                    Descricao = g.Key.Descricao,
                    Quantidade = g.Sum(x => x.Quantidade),
                    Total = g.Sum(x => x.Total)
                })
                .OrderBy(x => x.Grupo).ThenBy(x => x.Codigo)
                .ToListAsync(ct);
        }

        /// <summary>Legado: codigo LIKE '%.grupo.%' (grupo como segmento completo do codigo), ordenado pela quantidade vendida.</summary>
        public async Task<List<VendasGrupoItemDto>> GetVendasGrupoAsync(ItensGrupoFiltroDto f, CancellationToken ct)
        {
            var q = ItensVenda(f);
            var grupo = f.Grupo?.Trim();
            if (!string.IsNullOrEmpty(grupo))
            {
                var padrao = "." + grupo + ".";
                q = q.Where(x => x.Codigo.Contains(padrao));
            }
            return await q.GroupBy(x => new { x.IdProduto, x.Codigo, x.Descricao })
                .Select(g => new VendasGrupoItemDto
                {
                    IdProduto = g.Key.IdProduto,
                    Codigo = g.Key.Codigo,
                    Descricao = g.Key.Descricao,
                    QuantidadeVendida = g.Sum(x => x.Quantidade),
                    Total = g.Sum(x => x.Total)
                })
                .OrderBy(x => x.QuantidadeVendida).ThenBy(x => x.Codigo)
                .ToListAsync(ct);
        }

        /// <summary>Grupos existentes = valores distintos de SUBSTRING(Codigo,4,3) dos produtos (nao ha tabela de grupos).</summary>
        public async Task<List<GrupoProdutoLookupDto>> GetGruposAsync(CancellationToken ct)
            => await _db.Produtos.AsNoTracking()
                .Where(p => p.Codigo.Length >= 6)
                .GroupBy(p => p.Codigo.Substring(3, 3))
                .Select(g => new GrupoProdutoLookupDto { Codigo = g.Key, QtdProdutos = g.Count() })
                .OrderBy(g => g.Codigo)
                .ToListAsync(ct);
    }
}
