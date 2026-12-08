using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class EstatisticasVendaRepository : IEstatisticasVendaRepository
    {
        private readonly AppDbContext _db;

        public EstatisticasVendaRepository(AppDbContext db) => _db = db;

        /// <summary>
        /// NFs de venda para as estatisticas. Regra de "NF de venda" identica ao FechamentoNotaRepository:
        /// Status = AUTORIZADA (legado: status 'N'), TipoMovimento = SAIDA, CFOP (IdNaturezaOperacao) com Venda = 'S'
        /// e destinatario do tipo cliente (nulo/""/C/CLIENTE; legado: tipodestinatario = 'C').
        /// Vendedor = vendedor EXTERNO do cadastro do cliente (legado: clientes.id_vendedorexterno), nao o do pedido.
        /// Divergencia do legado: clientes sem vendedor externo continuam aparecendo (Vendedor vazio); o legado os
        /// excluia por usar INNER JOIN com vendedores. Valor = NotaFiscal.ValorNota (legado: vl_nota).
        /// </summary>
        public async Task<List<EstatisticaNotaDto>> GetNotasVendaAsync(DateTime? dataInicio, DateTime? dataFim, int? idVendedor, CancellationToken ct)
        {
            var notas = _db.NotaFiscals.AsNoTracking()
                .Where(n => n.Status == "AUTORIZADA" && (n.TipoMovimento == "SAIDA" || n.TipoMovimento == "S")
                    && (n.TipoDestinatario == null || n.TipoDestinatario == "" || n.TipoDestinatario == "C" || n.TipoDestinatario == "CLIENTE"));

            if (dataInicio.HasValue)
            {
                var ini = DateOnly.FromDateTime(dataInicio.Value);
                notas = notas.Where(n => n.DataEmissao >= ini);
            }
            if (dataFim.HasValue)
            {
                var fim = DateOnly.FromDateTime(dataFim.Value);
                notas = notas.Where(n => n.DataEmissao <= fim);
            }

            var q = from n in notas
                    join cf in _db.Cfops.AsNoTracking() on n.IdNaturezaOperacao equals cf.IdCfop
                    join c in _db.Clientes.AsNoTracking() on n.IdDestinatario equals (int?)c.IdCliente
                    join v in _db.Vendedores.AsNoTracking() on c.IdVendedorexterno equals v.IdVendedor into vj
                    from v in vj.DefaultIfEmpty()
                    join u in _db.Usuarios.AsNoTracking() on (v == null ? 0 : v.IdUsuario) equals u.IdUsuario into uj
                    from u in uj.DefaultIfEmpty()
                    where cf.Venda == "S"
                    select new { n, c, v, u };

            if (idVendedor.HasValue)
            {
                var idv = idVendedor.Value;
                q = q.Where(x => x.c.IdVendedorexterno == idv);
            }

            return await q.Select(x => new EstatisticaNotaDto
            {
                IdCliente = x.c.IdCliente,
                Cliente = x.c.Nome != "" ? x.c.Nome : x.c.Fantasia,
                IdVendedor = x.v == null ? 0 : x.v.IdVendedor,
                Vendedor = x.u == null ? "" : (x.u.NomeExibicao ?? x.u.NomeCompleto),
                DataEmissao = x.n.DataEmissao,
                ValorNota = x.n.ValorNota
            }).ToListAsync(ct);
        }
    }
}
