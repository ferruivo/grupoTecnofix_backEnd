using GrupoTecnofix_Api.BLL.Tributacao;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    /// <summary>
    /// Movimentacao de estoque DERIVADA (o legado gravava mov_estoque; o novo modelo nao tem tabela equivalente e nao se cria uma).
    /// Fontes (uniao de 3 consultas, ordenada por produto, data, tipo, id):
    ///  - ENTRADA  (+): Lote (DataEntrada, Quantidade); documento = NF de compra (Lote.NfCompra) e pedido de compra.
    ///  - SAIDA    (-): Consumolote (Data, Quantidade). O estoque do lote e baixado na LIBERACAO/alocacao (QtdUtilizada), nao na NF;
    ///             Situacao: LIBERADO (Notafiscal = 1234567890) | SEPARADO (0) | FATURADO (numero da NF).
    ///  - DEVOLUCAO: itens de NF AUTORIZADA com Finalidade 4 ou CFOP de devolucao: venda devolvida (NF ENTRADA, cliente) = +;
    ///             compra devolvida (NF SAIDA, fornecedor) = -. Sem lote (a NF nao referencia lote).
    /// NAO derivavel: ajustes/inventario (nao ha data nem registro), estoque inicial, obs/qtd anterior gravadas pelo legado,
    /// reversao de consumo (cancelamento/desalocacao apaga a linha de Consumolote), baixa de NF de saida sem Consumolote.
    /// Saldo acumulado: so com IdProduto e sem filtro de tipo/lote; saldo inicial = soma de todas as movimentacoes do produto antes do periodo
    /// (parte do zero na primeira movimentacao existente, nao do estoque real).
    /// </summary>
    public class MovimentacaoEstoqueRepository : IMovimentacaoEstoqueRepository
    {
        private readonly AppDbContext _db;

        public MovimentacaoEstoqueRepository(AppDbContext db) => _db = db;

        private static readonly string[] CfopsDevolucao =
            Enumerable.Range(1000, 7000).Select(n => n.ToString()).Where(NfeCabecalhoRegras.EhCfopDevolucao).ToArray();

        private IQueryable<MovimentacaoEstoqueItemDto> Entradas(DateOnly? ini, DateOnly? fim, int? idProduto, int? idLote)
        {
            var q = _db.Lotes.AsNoTracking().AsQueryable();
            if (ini.HasValue) q = q.Where(l => l.DataEntrada >= ini.Value);
            if (fim.HasValue) q = q.Where(l => l.DataEntrada <= fim.Value);
            if (idProduto.HasValue) q = q.Where(l => l.IdProduto == idProduto.Value);
            if (idLote.HasValue) q = q.Where(l => l.IdLote == idLote.Value);

            return from l in q
                   join p in _db.Produtos.AsNoTracking() on l.IdProduto equals p.IdProduto
                   select new MovimentacaoEstoqueItemDto
                   {
                       Data = l.DataEntrada,
                       Tipo = MovimentacaoEstoqueTipos.Entrada,
                       IdProduto = l.IdProduto,
                       CodigoProduto = p.Codigo,
                       Produto = p.Descricao,
                       IdLote = l.IdLote,
                       Quantidade = l.Quantidade,
                       Origem = "NF COMPRA",
                       NumeroNota = l.NfCompra > 0 ? (long?)l.NfCompra : null,
                       IdPedidoCompra = l.PedidoCompra > 0 ? (int?)l.PedidoCompra : null,
                       IdPedidoVenda = null,
                       ItemPedido = l.ItemPedidoCompra > 0 ? (int?)l.ItemPedidoCompra : null,
                       Situacao = null,
                       Usuario = null,
                       Ordem = 1,
                       OrigemId = l.IdLote
                   };
        }

        private IQueryable<MovimentacaoEstoqueItemDto> Saidas(DateOnly? ini, DateOnly? fim, int? idProduto, int? idLote)
        {
            var q = from c in _db.Consumolotes.AsNoTracking()
                    join l in _db.Lotes.AsNoTracking() on c.Idlote equals l.IdLote
                    select new { c, l, IdProd = c.Idproduto ?? l.IdProduto };
            if (ini.HasValue) q = q.Where(x => x.c.Data >= ini.Value);
            if (fim.HasValue) q = q.Where(x => x.c.Data <= fim.Value);
            if (idProduto.HasValue) q = q.Where(x => x.IdProd == idProduto.Value);
            if (idLote.HasValue) q = q.Where(x => x.c.Idlote == idLote.Value);

            return from x in q
                   join p in _db.Produtos.AsNoTracking() on x.IdProd equals p.IdProduto
                   select new MovimentacaoEstoqueItemDto
                   {
                       Data = x.c.Data,
                       Tipo = MovimentacaoEstoqueTipos.Saida,
                       IdProduto = x.IdProd,
                       CodigoProduto = p.Codigo,
                       Produto = p.Descricao,
                       IdLote = x.c.Idlote,
                       Quantidade = -x.c.Quantidade,
                       Origem = "CONSUMO LOTE",
                       NumeroNota = x.c.Notafiscal > 0 && x.c.Notafiscal != ConsumoLoteStatus.Liberado ? x.c.Notafiscal : null,
                       IdPedidoCompra = x.l.PedidoCompra > 0 ? (int?)x.l.PedidoCompra : null,
                       IdPedidoVenda = x.c.Idpedidovenda,
                       ItemPedido = x.c.Item,
                       Situacao = x.c.Notafiscal == ConsumoLoteStatus.Liberado ? "LIBERADO"
                                : (x.c.Notafiscal == null || x.c.Notafiscal == 0) ? "SEPARADO" : "FATURADO",
                       Usuario = x.c.Usuario,
                       Ordem = 3,
                       OrigemId = x.c.IdConsumolote
                   };
        }

        private IQueryable<MovimentacaoEstoqueItemDto> Devolucoes(DateOnly? ini, DateOnly? fim, int? idProduto)
        {
            var notas = _db.NotaFiscals.AsNoTracking().Where(n => n.Status == "AUTORIZADA");
            if (ini.HasValue) notas = notas.Where(n => n.DataEmissao >= ini.Value);
            if (fim.HasValue) notas = notas.Where(n => n.DataEmissao <= fim.Value);

            var q = from i in _db.NotaFiscalItems.AsNoTracking()
                    join n in notas on i.IdNotaFiscal equals n.IdNotaFiscal
                    join p in _db.Produtos.AsNoTracking() on i.IdProduto equals p.IdProduto
                    join cf in _db.Cfops.AsNoTracking() on n.IdNaturezaOperacao equals cf.IdCfop into cfj
                    from cf in cfj.DefaultIfEmpty()
                    let venda = (n.TipoMovimento == "ENTRADA" || n.TipoMovimento == "E")
                                && (n.TipoDestinatario == null || n.TipoDestinatario == "" || n.TipoDestinatario == "C" || n.TipoDestinatario == "CLIENTE")
                    let compra = (n.TipoMovimento == "SAIDA" || n.TipoMovimento == "S") && n.TipoDestinatario == "F"
                    where (venda || compra)
                          && (n.Finalidade == 4 || (cf != null && cf.Devolucao == "S") || (i.Cfop != null && CfopsDevolucao.Contains(i.Cfop)))
                    select new { i, n, p, venda };
            if (idProduto.HasValue) q = q.Where(x => x.i.IdProduto == idProduto.Value);

            return q.Select(x => new MovimentacaoEstoqueItemDto
            {
                Data = x.n.DataEmissao,
                Tipo = MovimentacaoEstoqueTipos.Devolucao,
                IdProduto = x.i.IdProduto,
                CodigoProduto = x.p.Codigo,
                Produto = x.p.Descricao,
                IdLote = null,
                Quantidade = x.venda ? x.i.Quantidade : -x.i.Quantidade,
                Origem = x.venda ? "NF DEVOLUCAO VENDA" : "NF DEVOLUCAO COMPRA",
                NumeroNota = x.n.NumeroNota,
                IdPedidoCompra = null,
                IdPedidoVenda = null,
                ItemPedido = x.i.Item,
                Situacao = null,
                Usuario = null,
                Ordem = 2,
                OrigemId = x.i.IdNotaFiscalItem
            });
        }

        private IQueryable<MovimentacaoEstoqueItemDto> Uniao(DateOnly? ini, DateOnly? fim, int? idProduto, int? idLote, string? tipo)
        {
            bool Inclui(string t) => string.IsNullOrEmpty(tipo) || string.Equals(tipo, t, StringComparison.OrdinalIgnoreCase);
            IQueryable<MovimentacaoEstoqueItemDto>? q = null;
            void Add(IQueryable<MovimentacaoEstoqueItemDto> s) => q = q == null ? s : q.Concat(s);

            if (Inclui(MovimentacaoEstoqueTipos.Entrada)) Add(Entradas(ini, fim, idProduto, idLote));
            // Devolucao nao tem lote: com filtro de lote nao entra.
            if (Inclui(MovimentacaoEstoqueTipos.Devolucao) && !idLote.HasValue) Add(Devolucoes(ini, fim, idProduto));
            if (Inclui(MovimentacaoEstoqueTipos.Saida)) Add(Saidas(ini, fim, idProduto, idLote));
            return q ?? Entradas(ini, fim, idProduto, idLote).Where(_ => false);
        }

        public async Task<(List<MovimentacaoEstoqueItemDto>, MovimentacaoEstoqueTotaisDto)> GetAsync(MovimentacaoEstoqueFiltroDto f, int? skip, int? take, CancellationToken ct)
        {
            DateOnly? ini = f.DataInicio.HasValue ? DateOnly.FromDateTime(f.DataInicio.Value) : null;
            DateOnly? fim = f.DataFim.HasValue ? DateOnly.FromDateTime(f.DataFim.Value) : null;
            var tipo = string.IsNullOrWhiteSpace(f.Tipo) ? null : f.Tipo.Trim();

            var q = Uniao(ini, fim, f.IdProduto, f.IdLote, tipo);

            var totais = new MovimentacaoEstoqueTotaisDto
            {
                QtdLinhas = await q.CountAsync(ct),
                TotalEntradas = await q.Where(x => x.Quantidade > 0).SumAsync(x => (decimal?)x.Quantidade, ct) ?? 0m,
                TotalSaidas = -(await q.Where(x => x.Quantidade < 0).SumAsync(x => (decimal?)x.Quantidade, ct) ?? 0m)
            };
            totais.Liquido = totais.TotalEntradas - totais.TotalSaidas;

            var ordenado = q.OrderBy(x => x.CodigoProduto).ThenBy(x => x.Data).ThenBy(x => x.Ordem).ThenBy(x => x.OrigemId);
            var paginado = ordenado.AsQueryable();
            if (skip.HasValue) paginado = paginado.Skip(skip.Value);
            if (take.HasValue) paginado = paginado.Take(take.Value);
            var itens = await paginado.ToListAsync(ct);

            // Saldo acumulado: apenas para um produto, sem filtro de tipo/lote (senao a soma nao representa o estoque).
            if (f.IdProduto.HasValue && tipo == null && !f.IdLote.HasValue)
            {
                var inicial = ini.HasValue
                    ? await Uniao(null, ini.Value.AddDays(-1), f.IdProduto, null, null).SumAsync(x => (decimal?)x.Quantidade, ct) ?? 0m
                    : 0m;
                totais.SaldoInicial = inicial;

                var anterior = (skip ?? 0) > 0
                    ? await ordenado.Take(skip!.Value).SumAsync(x => (decimal?)x.Quantidade, ct) ?? 0m
                    : 0m;
                var saldo = inicial + anterior;
                foreach (var it in itens)
                {
                    saldo += it.Quantidade;
                    it.Saldo = saldo;
                }
            }

            return (itens, totais);
        }
    }
}
