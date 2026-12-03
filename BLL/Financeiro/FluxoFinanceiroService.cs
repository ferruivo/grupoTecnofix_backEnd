using System.Globalization;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.BLL.Templates;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Financeiro;
using GrupoTecnofix_Api.Helpers;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Financeiro
{
    /// <summary>
    /// Fluxo de caixa previsto e relatorios resumo CP/CR.
    /// Semantica do legado (UFluxoCaixa.pas): somente titulos em aberto (datapagamento IS NULL) por vencimento real,
    /// com flag de fluxo; aqui: parcelas ABERTA|PARCIAL pelo Saldo. Nao ha tabela de saldo bancario, portanto o
    /// saldo acumulado parte de zero na data inicial (o legado partia do saldo dos bancos).
    /// </summary>
    public class FluxoFinanceiroService : IFluxoFinanceiroService
    {
        public const int MaxLinhasPadrao = 5000;
        public const int MaxDiasPeriodo = 366;

        private readonly IFluxoFinanceiroRepository _repo;
        private readonly int _maxLinhas;
        private readonly Func<DateOnly> _hoje;

        public FluxoFinanceiroService(IFluxoFinanceiroRepository repo, int maxLinhas = MaxLinhasPadrao, Func<DateOnly>? hoje = null)
        {
            _repo = repo;
            _maxLinhas = maxLinhas;
            _hoje = hoje ?? (() => DateOnly.FromDateTime(DateTime.Today));
        }

        // ---------------- fluxo ----------------

        public async Task<FluxoDto> GetAsync(FluxoFiltro f, CancellationToken ct = default)
        {
            if (f.De > f.Ate) throw new BadRequestException("A data inicial deve ser menor ou igual à data final.");
            if (f.Ate.DayNumber - f.De.DayNumber + 1 > MaxDiasPeriodo)
                throw new BadRequestException($"O período não pode ultrapassar {MaxDiasPeriodo} dias.");

            var ag = await _repo.GetFluxoAsync(f, ct);
            var r = new FluxoDto { De = f.De, Ate = f.Ate, SaldoInicial = 0m };

            r.EmAtraso.Entradas = ag.AtrasoReceber.Soma; r.EmAtraso.QtdParcelasReceber = ag.AtrasoReceber.Qtd;
            r.EmAtraso.Saidas = ag.AtrasoPagar.Soma; r.EmAtraso.QtdParcelasPagar = ag.AtrasoPagar.Qtd;
            r.EmAtraso.Saldo = r.EmAtraso.Entradas - r.EmAtraso.Saidas;

            var rec = ag.DiasReceber.ToDictionary(d => d.Data);
            var pag = ag.DiasPagar.ToDictionary(d => d.Data);
            var acumulado = 0m;
            foreach (var data in rec.Keys.Union(pag.Keys).Where(d => d >= f.De && d <= f.Ate).OrderBy(d => d))
            {
                rec.TryGetValue(data, out var e);
                pag.TryGetValue(data, out var s);
                var dia = new FluxoDiaDto
                {
                    Data = data,
                    Entradas = e?.Soma ?? 0m, QtdParcelasReceber = e?.Qtd ?? 0,
                    Saidas = s?.Soma ?? 0m, QtdParcelasPagar = s?.Qtd ?? 0
                };
                dia.SaldoDia = dia.Entradas - dia.Saidas;
                acumulado += dia.SaldoDia;
                dia.SaldoAcumulado = acumulado;
                r.Dias.Add(dia);
                r.Totais.Entradas += dia.Entradas; r.Totais.Saidas += dia.Saidas;
                r.Totais.QtdParcelasReceber += dia.QtdParcelasReceber; r.Totais.QtdParcelasPagar += dia.QtdParcelasPagar;
            }
            r.Totais.Saldo = r.Totais.Entradas - r.Totais.Saidas;
            return r;
        }

        public async Task<byte[]> ExportFluxoToExcelAsync(FluxoFiltro f, CancellationToken ct = default)
        {
            var r = await GetAsync(f, ct);
            var pt = GrupoTecnofix_Api.Helpers.PtBrFormat.Culture;
            var linhas = new List<FluxoExcelDto>
            {
                new() { Data = "Em atraso", Entradas = r.EmAtraso.Entradas, Saidas = r.EmAtraso.Saidas, SaldoDia = r.EmAtraso.Saldo,
                        SaldoAcumulado = 0m, SaldoAcumuladoComAtraso = r.EmAtraso.Saldo, ParcelasReceber = r.EmAtraso.QtdParcelasReceber, ParcelasPagar = r.EmAtraso.QtdParcelasPagar }
            };
            linhas.AddRange(r.Dias.Select(d => new FluxoExcelDto
            {
                Data = d.Data.ToString("dd/MM/yyyy", pt), Entradas = d.Entradas, Saidas = d.Saidas, SaldoDia = d.SaldoDia,
                SaldoAcumulado = d.SaldoAcumulado, SaldoAcumuladoComAtraso = r.EmAtraso.Saldo + d.SaldoAcumulado, ParcelasReceber = d.QtdParcelasReceber, ParcelasPagar = d.QtdParcelasPagar
            }));
            linhas.Add(new FluxoExcelDto
            {
                Data = "Total", Entradas = r.Totais.Entradas, Saidas = r.Totais.Saidas, SaldoDia = r.Totais.Saldo,
                SaldoAcumulado = r.Totais.Saldo, SaldoAcumuladoComAtraso = r.EmAtraso.Saldo + r.Totais.Saldo, ParcelasReceber = r.Totais.QtdParcelasReceber, ParcelasPagar = r.Totais.QtdParcelasPagar
            });
            return ExcelExporter.ExportToExcel(linhas, "Fluxo");
        }

        // ---------------- resumo CP/CR ----------------

        public async Task<ResumoTitulosDto> GetResumoAsync(bool receber, ResumoTitulosFiltro f, CancellationToken ct = default)
        {
            if (f.De.HasValue && f.Ate.HasValue && f.De > f.Ate)
                throw new BadRequestException("A data inicial deve ser menor ou igual à data final.");

            var linhas = await _repo.GetResumoAsync(receber, f, _maxLinhas + 1, ct);
            if (linhas.Count > _maxLinhas)
                throw new BadRequestException($"O relatório excede {_maxLinhas} registros. Restrinja o filtro (período, cliente/fornecedor ou status) e tente novamente.");

            var hoje = _hoje();
            var r = new ResumoTitulosDto { Receber = receber, Hoje = hoje, De = f.De, Ate = f.Ate, Filtros = DescreverFiltros(f), Linhas = linhas };
            foreach (var l in linhas)
            {
                var aberta = l.Status == "ABERTA" || l.Status == "PARCIAL";
                // Vencido/a vencer de parcelas em aberto: estrito (vencimento efetivo < hoje). A tolerancia legada de 5 dias
                // NAO reclassifica abertas: no legado ela so separa parcelas JA PAGAS (ver ClassificarLegado).
                l.Vencido = aberta && l.Vencimento < hoje;
                if (receber) ClassificarLegado(l, hoje, r);
                r.TotalOriginal += l.ValorOriginal;
                r.TotalSaldo += l.Saldo;
                if (l.Vencido) r.TotalVencido += l.Saldo;
                else if (aberta) r.TotalAVencer += l.Saldo;
            }
            return r;
        }

        /// <summary>
        /// Tolerancia do legado: UContasReceber.pas:505 (`if ZqryPesquisadias_atraso.Value &lt;= 5`, TFContasReceber.sBitBtn2Click).
        /// </summary>
        public const int ToleranciaDiasEmDia = 5;

        /// <summary>
        /// Regra legada do resumo de contas a receber (UContasReceber.pas:487-522 e CalcFields :777-790):
        /// dt_baixa nula (parcela nao paga) -> "aberto" (param totmamior7); paga -> dias_atraso = dt_pagto - vencimento_inicial
        /// (somente se vencimento_inicial &lt; hoje, senao 0); dias_atraso &lt;= 5 -> "em dia" (totalate5), senao atraso (totalate7).
        /// Usa o vencimento ORIGINAL (vencimento_inicial), nao o acordado. Apenas contagens; nao altera totais vencidos/a vencer.
        /// O legado de contas a pagar nao possui regra equivalente.
        /// </summary>
        private static void ClassificarLegado(ResumoTituloLinhaDto l, DateOnly hoje, ResumoTitulosDto r)
        {
            if (l.Status != "PAGA")
            {
                l.ClasseLegado = "ABERTO";
                l.DiasAtraso = l.VencimentoInicial < hoje ? hoje.DayNumber - l.VencimentoInicial.DayNumber : 0;
                r.QtdEmAberto++;
                return;
            }
            var pagto = l.DataPagamento ?? hoje;
            l.DiasAtraso = l.VencimentoInicial < hoje ? pagto.DayNumber - l.VencimentoInicial.DayNumber : 0;
            if (l.DiasAtraso <= ToleranciaDiasEmDia) { l.ClasseLegado = "EM_DIA"; r.QtdPagasEmDia++; }
            else { l.ClasseLegado = "ATRASO"; r.QtdPagasEmAtraso++; }
        }

        private static string DescreverFiltros(ResumoTitulosFiltro f)
        {
            var pt = GrupoTecnofix_Api.Helpers.PtBrFormat.Culture;
            var p = new List<string>();
            if (f.De.HasValue || f.Ate.HasValue)
                p.Add($"Vencimento: {(f.De.HasValue ? f.De.Value.ToString("dd/MM/yyyy", pt) : "início")} a {(f.Ate.HasValue ? f.Ate.Value.ToString("dd/MM/yyyy", pt) : "sem limite")}");
            if (f.IdParceiro.HasValue) p.Add($"Código do cadastro: {f.IdParceiro}");
            if (f.IdEmpresa.HasValue) p.Add($"Empresa: {f.IdEmpresa}");
            if (!string.IsNullOrWhiteSpace(f.Status)) p.Add($"Status: {f.Status.Trim().ToUpper()}");
            if (f.SomenteEmAberto) p.Add("Somente em aberto");
            return p.Count == 0 ? "Sem filtros" : string.Join(" | ", p);
        }

        public async Task<byte[]> ResumoPdfAsync(bool receber, ResumoTitulosFiltro f, CancellationToken ct = default)
            => ResumoTitulosPdfBuilder.Build(await GetResumoAsync(receber, f, ct));

        public async Task<byte[]> ResumoExcelAsync(bool receber, ResumoTitulosFiltro f, CancellationToken ct = default)
        {
            var r = await GetResumoAsync(receber, f, ct);
            var linhas = r.Linhas.Select(l => new ResumoTituloExcelDto
            {
                Documento = l.Documento ?? "", Parcela = l.NumeroParcela.ToString(), Parceiro = l.Parceiro,
                Vencimento = GrupoTecnofix_Api.Helpers.PtBrFormat.Date(l.Vencimento), ValorOriginal = l.ValorOriginal, Saldo = l.Saldo,
                Status = l.Status, Situacao = l.Vencido ? "Vencido" : "A vencer", DiasAtraso = l.DiasAtraso, ClasseLegado = l.ClasseLegado
            }).ToList();
            // Totais coerentes com o PDF (mesmos valores de ResumoTitulosDto).
            linhas.Add(new ResumoTituloExcelDto { Documento = "Total geral", ValorOriginal = r.TotalOriginal, Saldo = r.TotalSaldo });
            linhas.Add(new ResumoTituloExcelDto { Documento = "Vencidos (saldo)", Saldo = r.TotalVencido, Situacao = "Vencido" });
            linhas.Add(new ResumoTituloExcelDto { Documento = "A vencer (saldo)", Saldo = r.TotalAVencer, Situacao = "A vencer" });
            if (receber)
            {
                linhas.Add(new ResumoTituloExcelDto { Documento = "Pagas em dia (ate 5 dias)", Parcela = r.QtdPagasEmDia.ToString() });
                linhas.Add(new ResumoTituloExcelDto { Documento = "Pagas com atraso (> 5 dias)", Parcela = r.QtdPagasEmAtraso.ToString() });
                linhas.Add(new ResumoTituloExcelDto { Documento = "Em aberto", Parcela = r.QtdEmAberto.ToString() });
            }
            return ExcelExporter.ExportToExcel(linhas, receber ? "Contas a receber" : "Contas a pagar");
        }
    }
}
