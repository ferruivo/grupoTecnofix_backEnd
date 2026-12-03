using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Financeiro;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class FluxoFinanceiroRepository : IFluxoFinanceiroRepository
    {
        private readonly AppDbContext _db;

        public FluxoFinanceiroRepository(AppDbContext db) => _db = db;

        // Parcelas abertas (ABERTA|PARCIAL) de titulos nao cancelados, com vencimento efetivo <= Ate.
        private IQueryable<FluxoParcelaBase> BaseQuery(bool receber, FluxoFiltro f)
        {
            var ate = f.Ate;
            if (receber)
            {
                var q = from p in _db.ParcelaRecebers.AsNoTracking()
                        join t in _db.TituloRecebers.AsNoTracking() on p.IdTituloReceber equals t.IdTituloReceber
                        where (p.Status == "ABERTA" || p.Status == "PARCIAL") && t.Status != "CANCELADO"
                              && (p.VencimentoAcordado ?? p.VencimentoOriginal) <= ate
                        select new { p, t };
                if (f.IdEmpresa.HasValue) q = q.Where(x => x.t.IdEmpresa == f.IdEmpresa.Value);
                if (f.IdContaBancaria.HasValue) q = q.Where(x => x.p.IdContaBancaria == f.IdContaBancaria.Value);
                return q.Select(x => new FluxoParcelaBase { Data = x.p.VencimentoAcordado ?? x.p.VencimentoOriginal, Saldo = x.p.Saldo });
            }
            else
            {
                var q = from p in _db.ParcelaPagars.AsNoTracking()
                        join t in _db.TituloPagars.AsNoTracking() on p.IdTituloPagar equals t.IdTituloPagar
                        where (p.Status == "ABERTA" || p.Status == "PARCIAL") && t.Status != "CANCELADO"
                              && p.Vencimento <= ate
                        select new { p, t };
                if (!f.IncluirForaDoFluxo) q = q.Where(x => !x.t.ForaDoFluxo);
                if (f.IdEmpresa.HasValue) q = q.Where(x => x.t.IdEmpresa == f.IdEmpresa.Value);
                if (f.IdContaBancaria.HasValue) q = q.Where(x => x.p.IdContaBancaria == f.IdContaBancaria.Value);
                return q.Select(x => new FluxoParcelaBase { Data = x.p.Vencimento, Saldo = x.p.Saldo });
            }
        }

        /// <summary>Uma linha por data efetiva em De..Ate: soma de Saldo e quantidade (GROUP BY no banco).</summary>
        public IQueryable<FluxoDiaAgregado> DiasQuery(bool receber, FluxoFiltro f)
        {
            var de = f.De;
            return BaseQuery(receber, f).Where(x => x.Data >= de)
                .GroupBy(x => x.Data)
                .Select(g => new FluxoDiaAgregado { Data = g.Key, Soma = g.Sum(x => x.Saldo), Qtd = g.Count() });
        }

        /// <summary>Bloco em atraso (vencimento efetivo &lt; De): uma unica linha (ou nenhuma se vazio).</summary>
        public IQueryable<FluxoAtrasoAgregado> AtrasoQuery(bool receber, FluxoFiltro f)
        {
            var de = f.De;
            return BaseQuery(receber, f).Where(x => x.Data < de)
                .GroupBy(x => 1)
                .Select(g => new FluxoAtrasoAgregado { Soma = g.Sum(x => x.Saldo), Qtd = g.Count() });
        }

        public async Task<FluxoAgregado> GetFluxoAsync(FluxoFiltro f, CancellationToken ct)
        {
            var r = new FluxoAgregado();
            r.DiasReceber = await DiasQuery(true, f).ToListAsync(ct);
            r.DiasPagar = await DiasQuery(false, f).ToListAsync(ct);
            r.AtrasoReceber = await AtrasoQuery(true, f).FirstOrDefaultAsync(ct) ?? new FluxoAtrasoAgregado();
            r.AtrasoPagar = await AtrasoQuery(false, f).FirstOrDefaultAsync(ct) ?? new FluxoAtrasoAgregado();
            return r;
        }

        public async Task<List<ResumoTituloLinhaDto>> GetResumoAsync(bool receber, ResumoTitulosFiltro f, int take, CancellationToken ct)
        {
            var status = string.IsNullOrWhiteSpace(f.Status) ? null : f.Status.Trim().ToUpper();

            if (receber)
            {
                var q = from p in _db.ParcelaRecebers.AsNoTracking()
                        join t in _db.TituloRecebers.AsNoTracking() on p.IdTituloReceber equals t.IdTituloReceber
                        join c in _db.Clientes.AsNoTracking() on t.IdCliente equals c.IdCliente
                        select new { p, t, c.Nome, Venc = p.VencimentoAcordado ?? p.VencimentoOriginal };
                if (status != null) q = q.Where(x => x.p.Status == status); else q = q.Where(x => x.t.Status != "CANCELADO");
                if (f.SomenteEmAberto) q = q.Where(x => x.p.Status == "ABERTA" || x.p.Status == "PARCIAL");
                if (f.IdParceiro.HasValue) q = q.Where(x => x.t.IdCliente == f.IdParceiro.Value);
                if (f.IdEmpresa.HasValue) q = q.Where(x => x.t.IdEmpresa == f.IdEmpresa.Value);
                if (f.De.HasValue) { var de = f.De.Value; q = q.Where(x => x.Venc >= de); }
                if (f.Ate.HasValue) { var ate = f.Ate.Value; q = q.Where(x => x.Venc <= ate); }

                return await q.OrderBy(x => x.Venc).ThenBy(x => x.t.NumeroDocumento).ThenBy(x => x.p.Numero)
                    .Take(take)
                    .Select(x => new ResumoTituloLinhaDto
                    {
                        IdTitulo = x.t.IdTituloReceber, NumeroParcela = x.p.Numero, Documento = x.t.NumeroDocumento,
                        Parceiro = x.Nome, Vencimento = x.Venc, ValorOriginal = x.p.ValorOriginal, Saldo = x.p.Saldo, Status = x.p.Status,
                        VencimentoInicial = x.p.VencimentoOriginal,
                        DataPagamento = x.p.Status == "PAGA"
                            ? _db.BaixaRecebers.Where(b => b.IdParcelaReceber == x.p.IdParcelaReceber && b.Tipo != "ESTORNO"
                                && !_db.BaixaRecebers.Any(e => e.Tipo == "ESTORNO" && e.IdBaixaEstornada == b.IdBaixaReceber))
                                .Max(b => (DateOnly?)b.DataPagamento)
                            : null
                    }).ToListAsync(ct);
            }
            else
            {
                var q = from p in _db.ParcelaPagars.AsNoTracking()
                        join t in _db.TituloPagars.AsNoTracking() on p.IdTituloPagar equals t.IdTituloPagar
                        join fo in _db.Fornecedores.AsNoTracking() on t.IdFornecedor equals fo.IdFornecedor
                        select new { p, t, Nome = fo.Razaosocial ?? fo.Fantasia ?? "" };
                if (status != null) q = q.Where(x => x.p.Status == status); else q = q.Where(x => x.t.Status != "CANCELADO");
                if (f.SomenteEmAberto) q = q.Where(x => x.p.Status == "ABERTA" || x.p.Status == "PARCIAL");
                if (f.IdParceiro.HasValue) q = q.Where(x => x.t.IdFornecedor == f.IdParceiro.Value);
                if (f.IdEmpresa.HasValue) q = q.Where(x => x.t.IdEmpresa == f.IdEmpresa.Value);
                if (f.De.HasValue) { var de = f.De.Value; q = q.Where(x => x.p.Vencimento >= de); }
                if (f.Ate.HasValue) { var ate = f.Ate.Value; q = q.Where(x => x.p.Vencimento <= ate); }

                return await q.OrderBy(x => x.p.Vencimento).ThenBy(x => x.t.NumeroDocumento).ThenBy(x => x.p.Numero)
                    .Take(take)
                    .Select(x => new ResumoTituloLinhaDto
                    {
                        IdTitulo = x.t.IdTituloPagar, NumeroParcela = x.p.Numero, Documento = x.t.NumeroDocumento,
                        Parceiro = x.Nome, Vencimento = x.p.Vencimento, ValorOriginal = x.p.Valor, Saldo = x.p.Saldo, Status = x.p.Status
                    }).ToListAsync(ct);
            }
        }
    }
}
