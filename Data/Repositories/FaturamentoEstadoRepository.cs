using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class FaturamentoEstadoRepository : IFaturamentoEstadoRepository
    {
        private readonly AppDbContext _db;

        public FaturamentoEstadoRepository(AppDbContext db) => _db = db;

        /// <summary>Uma linha por NF de venda (ver NotasVendaQuery) com a UF do municipio do cliente.</summary>
        public async Task<List<FaturamentoEstadoNotaDto>> GetNotasAsync(FaturamentoEstadoFiltroDto f, CancellationToken ct)
        {
            var notas = NotasVendaQuery.Notas(_db, f.SomenteVendas, NotasVendaQuery.Dia(f.DataInicio), NotasVendaQuery.Dia(f.DataFim));
            var clientes = _db.Clientes.AsNoTracking().AsQueryable();
            if (f.IdCliente.HasValue) clientes = clientes.Where(c => c.IdCliente == f.IdCliente.Value);
            if (f.IdVendedor.HasValue) clientes = clientes.Where(c => c.IdVendedorinterno == f.IdVendedor.Value);

            var uf = f.Uf?.Trim().ToUpperInvariant();
            var municipios = _db.Municipios.AsNoTracking().AsQueryable();
            if (!string.IsNullOrEmpty(uf)) municipios = municipios.Where(m => m.Uf == uf);

            return await (from n in notas
                          join c in clientes on n.IdDestinatario equals (int?)c.IdCliente
                          join m in municipios on c.IdMunicipio equals m.IdMunicipio
                          select new FaturamentoEstadoNotaDto
                          {
                              Uf = m.Uf,
                              IdMunicipio = m.IdMunicipio,
                              Cidade = m.Nome,
                              IdCliente = c.IdCliente,
                              ValorProdutos = n.ValorProdutos,
                              ValorNota = n.ValorNota
                          }).ToListAsync(ct);
        }
    }
}
