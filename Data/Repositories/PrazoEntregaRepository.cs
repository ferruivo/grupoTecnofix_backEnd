using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    /// <summary>
    /// Itens de NF de venda (NotasVendaQuery: AUTORIZADA + SAIDA + CFOP Venda='S', cliente) com o prazo do item do pedido.
    /// Rastro igual ao legado: inotafiscal.idconsumo -> consumolote -> ipedidovenda (pedido + item) -> nosso_prazo.
    /// No novo modelo NossoPrazo e texto (o front grava yyyy-MM-dd); a interpretacao da data e feita no servico.
    /// </summary>
    public class PrazoEntregaRepository : IPrazoEntregaRepository
    {
        private readonly AppDbContext _db;

        public PrazoEntregaRepository(AppDbContext db) => _db = db;

        public async Task<List<PrazoEntregaItemBrutoDto>> GetItensAsync(DateOnly ini, DateOnly fim, int? idCliente, CancellationToken ct)
        {
            var notas = NotasVendaQuery.Notas(_db, true, ini, fim);
            if (idCliente.HasValue)
            {
                var idc = idCliente.Value;
                notas = notas.Where(n => n.IdDestinatario == idc);
            }

            var q = from i in _db.NotaFiscalItems.AsNoTracking()
                    join n in notas on i.IdNotaFiscal equals n.IdNotaFiscal
                    join c in _db.Clientes.AsNoTracking() on n.IdDestinatario equals (int?)c.IdCliente
                    join cl in _db.Consumolotes.AsNoTracking() on i.IdConsumo equals (int?)cl.IdConsumolote into clj
                    from cl in clj.DefaultIfEmpty()
                    join pi in _db.PedidosVendaItens.AsNoTracking()
                        on new { A = (int?)cl.Idpedidovenda, B = (int?)cl.Item } equals new { A = (int?)pi.IdPedidoVenda, B = (int?)pi.Item } into pij
                    from pi in pij.DefaultIfEmpty()
                    orderby n.DataEmissao, n.NumeroNota, i.Item
                    select new PrazoEntregaItemBrutoDto
                    {
                        NumeroNota = n.NumeroNota,
                        Emissao = n.DataEmissao,
                        IdCliente = c.IdCliente,
                        Cliente = c.Nome != "" ? c.Nome : c.Fantasia,
                        CodigoProduto = i.CodigoProduto,
                        DescricaoProduto = i.DescricaoProduto,
                        IdPedidoVenda = pi == null ? null : (int?)pi.IdPedidoVenda,
                        NossoPrazo = pi == null ? null : pi.NossoPrazo
                    };

            return await q.ToListAsync(ct);
        }

        public async Task<string?> GetNomeClienteAsync(int idCliente, CancellationToken ct)
            => await _db.Clientes.AsNoTracking().Where(c => c.IdCliente == idCliente)
                .Select(c => c.Nome != "" ? c.Nome : c.Fantasia).FirstOrDefaultAsync(ct);
    }
}
