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

            var rows = await (from n in notas
                              from i in n.NotaFiscalItems
                              select new
                              {
                                  n.DataEmissao,
                                  i.IdProduto,
                                  i.CodigoProduto,
                                  i.DescricaoProduto,
                                  i.Quantidade,
                                  i.PrecoUnitario
                              }).ToListAsync(ct);

            return rows.Select(r => new FaturamentoClienteLinhaDto
            {
                Ano = r.DataEmissao.Year,
                IdProduto = r.IdProduto,
                Codigo = r.CodigoProduto ?? "",
                Descricao = r.DescricaoProduto ?? "",
                Quantidade = r.Quantidade,
                Valor = r.Quantidade * r.PrecoUnitario
            }).ToList();
        }
    }
}
