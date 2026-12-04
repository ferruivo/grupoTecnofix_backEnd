using System.Globalization;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    /// <summary>
    /// Estatisticas de vendas (legado UEstatisticaVenda / UEstatisticaVendaVendedor / UEstatisticaVendaPeriodo).
    /// Base: NFs de venda (ver EstatisticasVendaRepository). Agregacao feita aqui, em memoria, sobre as NFs do periodo
    /// (o legado usava subselects por mes e, no periodo, a tabela temporaria tmp_estatiscavendas; ambos dispensados).
    /// Divergencias do legado: (1) filtro por periodo (DataInicio/DataFim) em vez de so "ano"; (2) o ranking mostra
    /// Qtd NFs, ticket medio, % e % acumulado em vez de 12 colunas mensais (o cruzado cliente x mes esta no relatorio por periodo);
    /// (3) "qtd de clientes" corta no top N por valor total (o legado apagava ate o N-esimo, idem); empates sao
    /// desempatados pelo nome do cliente.
    /// </summary>
    public class EstatisticasVendaService : IEstatisticasVendaService
    {
        private const int QtdPadrao = 10, QtdMax = 500, MaxMeses = 120;
        private static readonly CultureInfo Pt = new("pt-BR");

        private readonly IEstatisticasVendaRepository _repo;

        public EstatisticasVendaService(IEstatisticasVendaRepository repo) => _repo = repo;

        private static void ValidarPeriodo(RelatorioFiltroDto f)
        {
            if (f.DataInicio.HasValue && f.DataFim.HasValue && f.DataInicio.Value.Date > f.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");
        }

        // ---------- (a) por cliente ----------
        public Task<EstatisticaClientesDto> GetPorClienteAsync(EstatisticaClientesFiltroDto filtro, CancellationToken ct)
        {
            filtro.IdVendedor = null; // este relatorio nao filtra por vendedor
            return Ranking(filtro, ct);
        }

        // ---------- (b) por vendedor ----------
        public Task<EstatisticaClientesDto> GetPorVendedorAsync(EstatisticaClientesFiltroDto filtro, CancellationToken ct)
            => Ranking(filtro, ct);

        private async Task<EstatisticaClientesDto> Ranking(EstatisticaClientesFiltroDto f, CancellationToken ct)
        {
            ValidarPeriodo(f);
            var qtd = f.Qtd <= 0 ? QtdPadrao : Math.Min(f.Qtd, QtdMax);
            var notas = await _repo.GetNotasVendaAsync(f.DataInicio, f.DataFim, f.IdVendedor, ct);

            var total = notas.Sum(n => n.ValorNota);
            var grupos = notas.GroupBy(n => n.IdCliente)
                .Select(g => new
                {
                    IdCliente = g.Key,
                    g.First().Cliente,
                    g.First().Vendedor,
                    Qtd = g.Count(),
                    Valor = g.Sum(x => x.ValorNota)
                })
                .OrderByDescending(x => x.Valor).ThenBy(x => x.Cliente)
                .ToList();

            var itens = new List<EstatisticaClienteItemDto>();
            decimal acum = 0;
            foreach (var g in grupos.Take(qtd))
            {
                acum += g.Valor;
                itens.Add(new EstatisticaClienteItemDto
                {
                    Posicao = itens.Count + 1,
                    IdCliente = g.IdCliente,
                    Cliente = g.Cliente,
                    Vendedor = g.Vendedor,
                    QtdNotas = g.Qtd,
                    ValorTotal = g.Valor,
                    TicketMedio = g.Qtd == 0 ? 0 : Math.Round(g.Valor / g.Qtd, 2),
                    Percentual = total == 0 ? 0 : Math.Round(g.Valor / total * 100, 2),
                    PercentualAcumulado = total == 0 ? 0 : Math.Round(acum / total * 100, 2)
                });
            }

            return new EstatisticaClientesDto
            {
                TotalGeral = total,
                TotalClientes = grupos.Count,
                TotalNotas = notas.Count,
                TotalExibido = acum,
                Vendedor = f.IdVendedor.HasValue ? notas.Select(n => n.Vendedor).FirstOrDefault(v => v != "") : null,
                Itens = itens
            };
        }

        public async Task<byte[]> ExportPorClienteAsync(EstatisticaClientesFiltroDto filtro, CancellationToken ct)
            => ExportRanking("Estatística por cliente", await GetPorClienteAsync(filtro, ct));

        public async Task<byte[]> ExportPorVendedorAsync(EstatisticaClientesFiltroDto filtro, CancellationToken ct)
            => ExportRanking("Estatística por vendedor", await GetPorVendedorAsync(filtro, ct));

        private static byte[] ExportRanking(string aba, EstatisticaClientesDto r)
        {
            var colunas = new List<Coluna<EstatisticaClienteItemDto>>
            {
                Coluna<EstatisticaClienteItemDto>.Inteiro("#", x => x.Posicao),
                Coluna<EstatisticaClienteItemDto>.Inteiro("Cód. Cliente", x => x.IdCliente),
                Coluna<EstatisticaClienteItemDto>.Texto("Cliente", x => x.Cliente),
                Coluna<EstatisticaClienteItemDto>.Texto("Vendedor", x => x.Vendedor),
                Coluna<EstatisticaClienteItemDto>.Inteiro("Qtd NFs", x => x.QtdNotas),
                Coluna<EstatisticaClienteItemDto>.Decimal("Total", x => x.ValorTotal),
                Coluna<EstatisticaClienteItemDto>.Decimal("Ticket médio", x => x.TicketMedio),
                Coluna<EstatisticaClienteItemDto>.Decimal("%", x => x.Percentual),
                Coluna<EstatisticaClienteItemDto>.Decimal("% acum.", x => x.PercentualAcumulado)
            };
            var totais = new object?[] { null, null, "TOTAL EXIBIDO", null, r.Itens.Sum(i => i.QtdNotas), r.TotalExibido };
            return RelatorioExcel.Gerar(aba, colunas, r.Itens, totais);
        }

        // ---------- (c) por periodo / vendedor ----------
        public async Task<EstatisticaPeriodoDto> GetPorPeriodoAsync(EstatisticaPeriodoFiltroDto f, CancellationToken ct)
        {
            ValidarPeriodo(f);
            var notas = await _repo.GetNotasVendaAsync(f.DataInicio, f.DataFim, f.IdVendedor, ct);
            var r = new EstatisticaPeriodoDto { TotalGeral = notas.Sum(n => n.ValorNota), TotalNotas = notas.Count };
            if (notas.Count == 0 && !(f.DataInicio.HasValue && f.DataFim.HasValue)) return r;

            var ini = f.DataInicio.HasValue ? DateOnly.FromDateTime(f.DataInicio.Value) : notas.Min(n => n.DataEmissao);
            var fim = f.DataFim.HasValue ? DateOnly.FromDateTime(f.DataFim.Value) : notas.Max(n => n.DataEmissao);
            var m0 = new DateOnly(ini.Year, ini.Month, 1);
            var m1 = new DateOnly(fim.Year, fim.Month, 1);
            if (((m1.Year - m0.Year) * 12 + m1.Month - m0.Month) >= MaxMeses)
                throw new BadRequestException($"Período máximo de {MaxMeses} meses.");

            var meses = new List<DateOnly>();
            for (var m = m0; m <= m1; m = m.AddMonths(1)) meses.Add(m);
            var idx = meses.Select((m, i) => (m, i)).ToDictionary(x => x.m, x => x.i);
            r.Meses = meses.Select(m => m.ToString("MM/yyyy", Pt)).ToList();

            int Ix(EstatisticaNotaDto n) => idx[new DateOnly(n.DataEmissao.Year, n.DataEmissao.Month, 1)];

            r.Serie = meses.Select((m, i) =>
            {
                var d = notas.Where(n => Ix(n) == i).ToList();
                return new EstatisticaSeriePontoDto
                {
                    Competencia = r.Meses[i],
                    Total = d.Sum(n => n.ValorNota),
                    QtdNotas = d.Count,
                    QtdClientes = d.Select(n => n.IdCliente).Distinct().Count()
                };
            }).ToList();

            r.SerieVendedores = notas.GroupBy(n => n.Vendedor == "" ? "(sem vendedor)" : n.Vendedor)
                .Select(g => new EstatisticaSerieVendedorDto
                {
                    Vendedor = g.Key,
                    Valores = Enumerable.Range(0, meses.Count).Select(i => g.Where(n => Ix(n) == i).Sum(n => n.ValorNota)).ToList(),
                    Total = g.Sum(n => n.ValorNota)
                })
                .OrderBy(v => v.Vendedor, StringComparer.CurrentCultureIgnoreCase).ToList();

            r.Clientes = notas.GroupBy(n => n.IdCliente)
                .Select(g => new EstatisticaPeriodoClienteDto
                {
                    IdCliente = g.Key,
                    Cliente = g.First().Cliente,
                    Vendedor = g.First().Vendedor,
                    Valores = Enumerable.Range(0, meses.Count).Select(i => g.Where(n => Ix(n) == i).Sum(n => n.ValorNota)).ToList(),
                    Total = g.Sum(n => n.ValorNota)
                })
                .OrderByDescending(c => c.Total).ThenBy(c => c.Cliente).ToList();
            r.TotalClientes = r.Clientes.Count;
            return r;
        }

        public async Task<byte[]> ExportPorPeriodoAsync(EstatisticaPeriodoFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetPorPeriodoAsync(filtro, ct);
            var colunas = new List<Coluna<EstatisticaPeriodoClienteDto>>
            {
                Coluna<EstatisticaPeriodoClienteDto>.Inteiro("Cód. Cliente", x => x.IdCliente),
                Coluna<EstatisticaPeriodoClienteDto>.Texto("Cliente", x => x.Cliente),
                Coluna<EstatisticaPeriodoClienteDto>.Texto("Vendedor", x => x.Vendedor)
            };
            for (var i = 0; i < r.Meses.Count; i++)
            {
                var k = i;
                colunas.Add(Coluna<EstatisticaPeriodoClienteDto>.Decimal(r.Meses[k], x => x.Valores[k]));
            }
            colunas.Add(Coluna<EstatisticaPeriodoClienteDto>.Decimal("Total", x => x.Total));

            var totais = new List<object?> { null, "TOTAL", null };
            totais.AddRange(r.Serie.Select(s => (object?)s.Total));
            totais.Add(r.TotalGeral);
            return RelatorioExcel.Gerar("Estatística por período", colunas, r.Clientes, totais);
        }
    }
}
