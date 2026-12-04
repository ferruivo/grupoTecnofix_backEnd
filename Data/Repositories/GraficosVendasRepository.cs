using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    /// <summary>
    /// Base dos graficos de vendas (legado: SUM(notafiscal.vl_nota) com status 'N' e tipodestinatario 'C').
    /// NF de venda = NotasVendaQuery (AUTORIZADA + SAIDA + CFOP Venda = 'S'); valor = NotaFiscal.ValorNota.
    /// Divergencia do legado: o legado nao filtrava por CFOP de venda.
    /// </summary>
    public class GraficosVendasRepository : IGraficosVendasRepository
    {
        private readonly AppDbContext _db;

        public GraficosVendasRepository(AppDbContext db) => _db = db;

        public async Task<List<VendaDiaDto>> GetVendasPorDiaAsync(DateOnly ini, DateOnly fim, int? idCliente, CancellationToken ct)
        {
            var notas = NotasVendaQuery.Notas(_db, true, ini, fim);
            if (idCliente.HasValue)
            {
                var idc = idCliente.Value;
                notas = notas.Where(n => n.IdDestinatario == idc);
            }

            return await notas
                .GroupBy(n => n.DataEmissao)
                .Select(g => new VendaDiaDto { Data = g.Key, Valor = g.Sum(n => n.ValorNota), QtdNotas = g.Count() })
                .OrderBy(x => x.Data)
                .ToListAsync(ct);
        }

        public async Task<string?> GetNomeClienteAsync(int idCliente, CancellationToken ct)
            => await _db.Clientes.AsNoTracking().Where(c => c.IdCliente == idCliente)
                .Select(c => c.Nome != "" ? c.Nome : c.Fantasia).FirstOrDefaultAsync(ct);
    }
}
