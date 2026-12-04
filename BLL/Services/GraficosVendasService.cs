using System.Globalization;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    /// <summary>
    /// Graficos de vendas (legado uGraficoVendasMes / uGraficoVendasClientes / uGraficoVendasClientes_periodico).
    /// Os dados vem agregados por dia do repositorio e sao reagrupados aqui. O front exibe grafico + tabela.
    /// </summary>
    public class GraficosVendasService : IGraficosVendasService
    {
        private const int MaxAnos = 30;
        private static readonly CultureInfo Pt = new("pt-BR");
        private static readonly string[] Meses = { "Jan", "Fev", "Mar", "Abr", "Mai", "Jun", "Jul", "Ago", "Set", "Out", "Nov", "Dez" };

        private readonly IGraficosVendasRepository _repo;

        public GraficosVendasService(IGraficosVendasRepository repo) => _repo = repo;

        private static void ValidarAno(int ano, string campo)
        {
            if (ano < 1900 || ano > 2999) throw new BadRequestException($"{campo} inválido.");
        }

        private async Task<string> NomeClienteAsync(int? idCliente, CancellationToken ct)
        {
            if (!idCliente.HasValue || idCliente.Value <= 0) return "Todos os clientes";
            var nome = await _repo.GetNomeClienteAsync(idCliente.Value, ct);
            return nome is null ? throw new BadRequestException("Cliente não encontrado.") : $"{idCliente} - {nome}";
        }

        private static int? IdCli(int? id) => id.HasValue && id.Value > 0 ? id : null;

        // ---------- (a) por mes ----------
        public async Task<GraficoVendasMesDto> GetPorMesAsync(GraficoVendasMesFiltroDto f, CancellationToken ct)
        {
            ValidarAno(f.Ano, "Ano");
            var mes = f.Mes is null or 0 ? (int?)null : f.Mes;
            if (mes is < 1 or > 12) throw new BadRequestException("Mês inválido.");

            var ini = mes is null ? new DateOnly(f.Ano, 1, 1) : new DateOnly(f.Ano, mes.Value, 1);
            var fim = mes is null ? new DateOnly(f.Ano, 12, 31) : ini.AddMonths(1).AddDays(-1);
            var dias = await _repo.GetVendasPorDiaAsync(ini, fim, null, ct);

            var r = new GraficoVendasMesDto
            {
                Ano = f.Ano,
                Mes = mes,
                Agrupamento = mes is null ? "mes" : "dia",
                Total = dias.Sum(d => d.Valor),
                TotalNotas = dias.Sum(d => d.QtdNotas)
            };
            if (mes is null)
            {
                r.Itens = Enumerable.Range(1, 12).Select(m =>
                {
                    var d = dias.Where(x => x.Data.Month == m).ToList();
                    return new GraficoVendasPontoDto { Rotulo = Meses[m - 1], Valor = d.Sum(x => x.Valor), QtdNotas = d.Sum(x => x.QtdNotas) };
                }).ToList();
            }
            else
            {
                r.Itens = dias.Select(d => new GraficoVendasPontoDto { Rotulo = d.Data.ToString("dd/MM", Pt), Valor = d.Valor, QtdNotas = d.QtdNotas }).ToList();
            }
            return r;
        }

        public async Task<byte[]> ExportPorMesAsync(GraficoVendasMesFiltroDto filtro, CancellationToken ct)
            => ExportPontos("Vendas por mês", filtro.Mes is null or 0 ? "Mês" : "Dia", (await GetPorMesAsync(filtro, ct)).Itens);

        private static byte[] ExportPontos(string aba, string titulo, List<GraficoVendasPontoDto> itens)
        {
            var colunas = new List<Coluna<GraficoVendasPontoDto>>
            {
                Coluna<GraficoVendasPontoDto>.Texto(titulo, x => x.Rotulo),
                Coluna<GraficoVendasPontoDto>.Inteiro("Qtd NFs", x => x.QtdNotas),
                Coluna<GraficoVendasPontoDto>.Decimal("Total vendas", x => x.Valor)
            };
            var totais = new object?[] { "TOTAL", itens.Sum(i => i.QtdNotas), itens.Sum(i => i.Valor) };
            return RelatorioExcel.Gerar(aba, colunas, itens, totais);
        }

        // ---------- (b) por cliente, anual ----------
        public async Task<GraficoVendasClienteDto> GetPorClienteAsync(GraficoVendasClienteFiltroDto f, CancellationToken ct)
        {
            var anoFim = f.AnoFinal ?? f.AnoInicial;
            ValidarAno(f.AnoInicial, "Ano inicial");
            ValidarAno(anoFim, "Ano final");
            if (f.AnoInicial > anoFim) throw new BadRequestException("Ano inicial não pode ser maior que o ano final.");
            if (anoFim - f.AnoInicial >= MaxAnos) throw new BadRequestException($"Período máximo de {MaxAnos} anos.");

            var idCli = IdCli(f.IdCliente);
            var r = new GraficoVendasClienteDto { IdCliente = idCli, Cliente = await NomeClienteAsync(idCli, ct) };
            var dias = await _repo.GetVendasPorDiaAsync(new DateOnly(f.AnoInicial, 1, 1), new DateOnly(anoFim, 12, 31), idCli, ct);
            r.Itens = Enumerable.Range(f.AnoInicial, anoFim - f.AnoInicial + 1).Select(a =>
            {
                var d = dias.Where(x => x.Data.Year == a).ToList();
                return new GraficoVendasPontoDto { Rotulo = a.ToString(Pt), Valor = d.Sum(x => x.Valor), QtdNotas = d.Sum(x => x.QtdNotas) };
            }).ToList();
            r.Total = r.Itens.Sum(i => i.Valor);
            r.TotalNotas = r.Itens.Sum(i => i.QtdNotas);
            return r;
        }

        public async Task<byte[]> ExportPorClienteAsync(GraficoVendasClienteFiltroDto filtro, CancellationToken ct)
            => ExportPontos("Vendas x cliente", "Ano", (await GetPorClienteAsync(filtro, ct)).Itens);

        // ---------- (c) comparativo de 2 periodos ----------
        public async Task<GraficoVendasClientePeriodosDto> GetClientePeriodosAsync(GraficoVendasClientePeriodosFiltroDto f, CancellationToken ct)
        {
            if (f.Inicio1 is null || f.Fim1 is null || f.Inicio2 is null || f.Fim2 is null)
                throw new BadRequestException("Informe os dois períodos (início e fim).");
            var idCli = IdCli(f.IdCliente);
            var r = new GraficoVendasClientePeriodosDto { IdCliente = idCli, Cliente = await NomeClienteAsync(idCli, ct) };

            var periodos = new[]
            {
                (DateOnly.FromDateTime(f.Inicio1.Value), DateOnly.FromDateTime(f.Fim1.Value)),
                (DateOnly.FromDateTime(f.Inicio2.Value), DateOnly.FromDateTime(f.Fim2.Value))
            };
            for (var i = 0; i < 2; i++)
            {
                var (ini, fim) = periodos[i];
                if (ini > fim) throw new BadRequestException($"Período {i + 1}: data inicial não pode ser maior que a final.");
                var dias = await _repo.GetVendasPorDiaAsync(ini, fim, idCli, ct);
                r.Periodos.Add(new GraficoVendasPeriodoDto
                {
                    Rotulo = $"{ini.ToString("dd/MM/yyyy", Pt)} a {fim.ToString("dd/MM/yyyy", Pt)}",
                    Inicio = ini,
                    Fim = fim,
                    Valor = dias.Sum(d => d.Valor),
                    QtdNotas = dias.Sum(d => d.QtdNotas)
                });
            }
            r.Diferenca = r.Periodos[1].Valor - r.Periodos[0].Valor;
            r.VariacaoPercentual = r.Periodos[0].Valor == 0 ? null : Math.Round(r.Diferenca / r.Periodos[0].Valor * 100, 2);
            return r;
        }

        public async Task<byte[]> ExportClientePeriodosAsync(GraficoVendasClientePeriodosFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetClientePeriodosAsync(filtro, ct);
            var colunas = new List<Coluna<GraficoVendasPeriodoDto>>
            {
                Coluna<GraficoVendasPeriodoDto>.Texto("Período", x => x.Rotulo),
                Coluna<GraficoVendasPeriodoDto>.Inteiro("Qtd NFs", x => x.QtdNotas),
                Coluna<GraficoVendasPeriodoDto>.Decimal("Total vendas", x => x.Valor)
            };
            var totais = new object?[] { "DIFERENÇA (2 - 1)", r.Periodos.Sum(p => p.QtdNotas), r.Diferenca };
            return RelatorioExcel.Gerar("Vendas x cliente períodos", colunas, r.Periodos, totais);
        }
    }
}
