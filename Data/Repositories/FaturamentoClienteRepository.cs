using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class FaturamentoClienteRepository : IFaturamentoClienteRepository
    {
        private readonly AppDbContext _db;

        public FaturamentoClienteRepository(AppDbContext db) => _db = db;

        /// <summary>Itens de NF de venda (ver NotasVendaQuery) de 01/01/anoInicial a 31/12/anoFinal, opcionalmente de um cliente.</summary>
        public async Task<List<FaturamentoClienteLinhaDto>> GetLinhasAsync(FaturamentoClienteFiltroDto f, int anoInicial, int anoFinal, CancellationToken ct)
        {
            var notas = NotasVendaQuery.Notas(_db, f.SomenteVendas, new DateOnly(anoInicial, 1, 1), new DateOnly(anoFinal, 12, 31));
            if (f.IdCliente is > 0)
            {
                var idc = f.IdCliente.Value;
                notas = notas.Where(n => n.IdDestinatario == idc);
            }

            // Codigo/descricao: snapshot do item da NF; NFs emitidas pelo sistema novo nao gravam o snapshot,
            // entao cai para o cadastro de produto. Cliente vem do cadastro (destinatario da NF).
            var rows = await (from n in notas
                              from i in n.NotaFiscalItems
                              join p in _db.Produtos.AsNoTracking() on i.IdProduto equals p.IdProduto into pj
                              from p in pj.DefaultIfEmpty()
                              join c in _db.Clientes.AsNoTracking() on n.IdDestinatario equals (int?)c.IdCliente into cj
                              from c in cj.DefaultIfEmpty()
                              select new
                              {
                                  n.DataEmissao,
                                  i.IdProduto,
                                  i.CodigoProduto,
                                  i.DescricaoProduto,
                                  PCodigo = p == null ? null : p.Codigo,
                                  PDescricao = p == null ? null : p.Descricao,
                                  IdCliente = c == null ? (int?)null : c.IdCliente,
                                  CNome = c == null ? null : (c.Nome != "" ? c.Nome : c.Fantasia),
                                  i.Quantidade,
                                  i.PrecoUnitario
                              }).ToListAsync(ct);

            return rows.Select(r => new FaturamentoClienteLinhaDto
            {
                Ano = r.DataEmissao.Year,
                IdProduto = r.IdProduto,
                IdCliente = r.IdCliente ?? 0,
                Cliente = r.CNome ?? "",
                Codigo = !string.IsNullOrWhiteSpace(r.CodigoProduto) ? r.CodigoProduto : r.PCodigo ?? "",
                Descricao = !string.IsNullOrWhiteSpace(r.DescricaoProduto) ? r.DescricaoProduto : r.PDescricao ?? "",
                Quantidade = r.Quantidade,
                Valor = r.Quantidade * r.PrecoUnitario
            }).ToList();
        }
    }
}
