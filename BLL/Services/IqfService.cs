using System.Globalization;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    /// <summary>
    /// IQF - Indice de Qualidade de Fornecedor (legado uImpConsultaIqf / IQFGeral.rav, IQFIndividual.rav).
    /// Regra legada: lotes com status A/C/R (aprovado/condicional/reprovado; "I" aguardando inspecao fica fora),
    /// agrupados pelo mes de lote.data_entrada, fornecedor = pedido de compra do lote.
    /// Indice = (A*1,0 + C*0,7 + R*0,5) / (A+C+R) * 100. Media do fornecedor = media dos indices dos meses COM lotes.
    /// Adaptacao: o novo modelo nao tem fornecedores.classfor (legado filtrava classfor='C'), entao entram todos os
    /// fornecedores com lotes no periodo. A inspecao e o proprio Lote.Status (LoteInspecao guarda so medicoes de
    /// especificacao). Meses sem lotes vem como null (legado mostrava 0); linha so aparece se houver lote no periodo.
    /// </summary>
    public class IqfService : IIqfService
    {
        private const decimal PesoA = 1.0m, PesoC = 0.7m, PesoR = 0.5m;
        private static readonly string[] Meses = { "Jan", "Fev", "Mar", "Abr", "Mai", "Jun", "Jul", "Ago", "Set", "Out", "Nov", "Dez" };

        private readonly IIqfRepository _repo;

        public IqfService(IIqfRepository repo) => _repo = repo;

        internal static decimal? Indice(int a, int c, int r)
        {
            var t = a + c + r;
            return t == 0 ? null : Math.Round((a * PesoA + c * PesoC + r * PesoR) / t * 100, 2);
        }

        private static (int ano, int mi, int mf) Validar(IqfFiltroDto f)
        {
            var ano = f.Ano ?? DateTime.Today.Year;
            if (ano < 1990 || ano > 2100) throw new BadRequestException("Ano inválido.");
            if (f.MesInicial < 1 || f.MesInicial > 12 || f.MesFinal < 1 || f.MesFinal > 12)
                throw new BadRequestException("Mês deve estar entre 1 e 12.");
            if (f.MesInicial > f.MesFinal) throw new BadRequestException("Mês inicial não pode ser maior que o final.");
            return (ano, f.MesInicial, f.MesFinal);
        }

        public async Task<IqfGeralDto> GetGeralAsync(IqfFiltroDto f, CancellationToken ct)
        {
            var (ano, mi, mf) = Validar(f);
            var dados = await _repo.GetContagensAsync(ano, mi, mf, null, ct);
            var r = new IqfGeralDto { Ano = ano, MesInicial = mi, MesFinal = mf };
            var t = r.Totais;

            foreach (var g in dados.GroupBy(d => d.IdFornecedor).OrderBy(g => g.First().Fornecedor, StringComparer.OrdinalIgnoreCase))
            {
                var linha = new IqfGeralLinhaDto { IdFornecedor = g.Key, Fornecedor = g.First().Fornecedor };
                for (var m = mi; m <= mf; m++)
                {
                    int Q(string s) => g.Where(x => x.Mes == m && x.Status == s).Sum(x => x.Total);
                    int a = Q("A"), c = Q("C"), rp = Q("R");
                    linha.Indices[m - 1] = Indice(a, c, rp);
                    linha.TotalLotes += a + c + rp;
                    t.Aprovados[m - 1] += a;
                    t.Condicionais[m - 1] += c;
                    t.Reprovados[m - 1] += rp;
                }
                var com = linha.Indices.Where(x => x.HasValue).Select(x => x!.Value).ToList();
                linha.Media = com.Count == 0 ? 0 : Math.Round(com.Average(), 2);
                r.Linhas.Add(linha);
            }

            for (var m = 0; m < 12; m++) t.Indices[m] = Indice(t.Aprovados[m], t.Condicionais[m], t.Reprovados[m]);
            t.TotalAprovados = t.Aprovados.Sum();
            t.TotalCondicionais = t.Condicionais.Sum();
            t.TotalReprovados = t.Reprovados.Sum();
            t.IndiceGeral = Indice(t.TotalAprovados, t.TotalCondicionais, t.TotalReprovados);
            return r;
        }

        public async Task<IqfIndividualDto> GetIndividualAsync(IqfFiltroDto f, CancellationToken ct)
        {
            var (ano, mi, mf) = Validar(f);
            if (f.IdFornecedor is not > 0) throw new BadRequestException("Informe o fornecedor.");
            var id = f.IdFornecedor.Value;
            var nome = await _repo.GetNomeFornecedorAsync(id, ct) ?? throw new BadRequestException("Fornecedor não encontrado.");
            var dados = await _repo.GetContagensAsync(ano, mi, mf, id, ct);

            var r = new IqfIndividualDto { Ano = ano, MesInicial = mi, MesFinal = mf, IdFornecedor = id, Fornecedor = $"{id:000000} - {nome}" };
            for (var m = mi; m <= mf; m++)
            {
                int Q(string s) => dados.Where(x => x.Mes == m && x.Status == s).Sum(x => x.Total);
                int a = Q("A"), c = Q("C"), rp = Q("R");
                r.Meses.Add(new IqfIndividualMesDto
                {
                    Mes = m, Rotulo = Meses[m - 1], Aprovado = a, Condicional = c, Reprovado = rp,
                    Total = a + c + rp, Indice = Indice(a, c, rp)
                });
            }
            r.TotalAprovados = r.Meses.Sum(x => x.Aprovado);
            r.TotalCondicionais = r.Meses.Sum(x => x.Condicional);
            r.TotalReprovados = r.Meses.Sum(x => x.Reprovado);
            r.TotalLotes = r.TotalAprovados + r.TotalCondicionais + r.TotalReprovados;
            r.IndiceGeral = Indice(r.TotalAprovados, r.TotalCondicionais, r.TotalReprovados);
            var com = r.Meses.Where(x => x.Indice.HasValue).Select(x => x.Indice!.Value).ToList();
            r.Media = com.Count == 0 ? null : Math.Round(com.Average(), 2);
            return r;
        }

        public async Task<byte[]> ExportGeralAsync(IqfFiltroDto f, CancellationToken ct)
        {
            var r = await GetGeralAsync(f, ct);
            var colunas = new List<Coluna<IqfGeralLinhaDto>>
            {
                Coluna<IqfGeralLinhaDto>.Inteiro("Código", x => x.IdFornecedor),
                Coluna<IqfGeralLinhaDto>.Texto("Fornecedor", x => x.Fornecedor)
            };
            for (var i = 0; i < 12; i++)
            {
                var k = i;
                colunas.Add(Coluna<IqfGeralLinhaDto>.Decimal(Meses[i].ToUpperInvariant(), x => x.Indices[k]));
            }
            colunas.Add(Coluna<IqfGeralLinhaDto>.Decimal("Média", x => x.Media));
            var totais = new List<object?> { "", "ÍNDICE GERAL" };
            totais.AddRange(r.Totais.Indices.Select(x => (object?)x));
            totais.Add(r.Totais.IndiceGeral);
            return RelatorioExcel.Gerar("IQF geral", colunas, r.Linhas, totais);
        }

        public async Task<byte[]> ExportIndividualAsync(IqfFiltroDto f, CancellationToken ct)
        {
            var r = await GetIndividualAsync(f, ct);
            var colunas = new List<Coluna<IqfIndividualMesDto>>
            {
                Coluna<IqfIndividualMesDto>.Texto("Mês", x => x.Rotulo),
                Coluna<IqfIndividualMesDto>.Inteiro("Aprovado", x => x.Aprovado),
                Coluna<IqfIndividualMesDto>.Inteiro("Condicional", x => x.Condicional),
                Coluna<IqfIndividualMesDto>.Inteiro("Reprovado", x => x.Reprovado),
                Coluna<IqfIndividualMesDto>.Inteiro("Total", x => x.Total),
                Coluna<IqfIndividualMesDto>.Decimal("Índice %", x => x.Indice)
            };
            var totais = new object?[] { "TOTAL", r.TotalAprovados, r.TotalCondicionais, r.TotalReprovados, r.TotalLotes, r.IndiceGeral };
            return RelatorioExcel.Gerar("IQF individual", colunas, r.Meses, totais);
        }
    }
}
