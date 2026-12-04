using System.Globalization;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    /// <summary>
    /// Estatistica de Prazo de Entrega (legado uImpGrafPrazoEntrega / PrazoEntrega.rav).
    /// Regra legada: por mes, Fornecidos = itens de NF no mes; Atrasados = itens com nf.emissao &gt; pedido.nosso_prazo;
    /// Indice = Atrasados / Fornecidos * 100 (% de atraso); Meta digitada na tela; detalhe = itens atrasados com
    /// dias = emissao - nosso_prazo.
    /// Adaptacao: NossoPrazo e texto no novo modelo; aceitamos yyyy-MM-dd (formato gravado pelo front, com ou sem hora)
    /// e dd/MM/yyyy. Itens sem pedido vinculado ou com prazo vazio/nao interpretavel contam como Fornecidos mas nunca
    /// como Atrasados, e sao contabilizados em SemPrazo. AtingiuMeta = Indice &lt;= Meta.
    /// Divergencias: periodo pode cruzar anos (max 24 meses; o legado exigia o mesmo ano) e o detalhe cobre o periodo
    /// inteiro (o legado so listava o ultimo mes por um bug de variavel).
    /// </summary>
    public class PrazoEntregaService : IPrazoEntregaService
    {
        private const int MaxMeses = 24;
        private static readonly CultureInfo Pt = new("pt-BR");
        private static readonly string[] Formatos =
            { "yyyy-MM-dd", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ss.FFFFFFF", "yyyy-MM-dd HH:mm:ss", "dd/MM/yyyy", "d/M/yyyy" };

        private readonly IPrazoEntregaRepository _repo;

        public PrazoEntregaService(IPrazoEntregaRepository repo) => _repo = repo;

        internal static DateOnly? ParsePrazo(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            s = s.Trim();
            if (DateTime.TryParseExact(s, Formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return DateOnly.FromDateTime(dt);
            return null;
        }

        private static decimal Pct(int parte, int total) => total == 0 ? 0 : Math.Round((decimal)parte / total * 100, 2);

        public async Task<PrazoEntregaDto> GetAsync(PrazoEntregaFiltroDto f, CancellationToken ct)
        {
            if (f.DataInicio is null || f.DataFim is null) throw new BadRequestException("Informe o período.");
            var ini = DateOnly.FromDateTime(f.DataInicio.Value);
            var fim = DateOnly.FromDateTime(f.DataFim.Value);
            if (ini > fim) throw new BadRequestException("Data inicial não pode ser maior que a data final.");
            var m0 = new DateOnly(ini.Year, ini.Month, 1);
            var m1 = new DateOnly(fim.Year, fim.Month, 1);
            if ((m1.Year - m0.Year) * 12 + m1.Month - m0.Month >= MaxMeses)
                throw new BadRequestException($"Período máximo de {MaxMeses} meses.");
            if (f.Meta < 0 || f.Meta > 100) throw new BadRequestException("Meta deve estar entre 0 e 100.");

            var idCli = f.IdCliente is > 0 ? f.IdCliente : null;
            var r = new PrazoEntregaDto { DataInicio = ini, DataFim = fim, IdCliente = idCli, Meta = f.Meta };
            if (idCli.HasValue)
            {
                var nome = await _repo.GetNomeClienteAsync(idCli.Value, ct) ?? throw new BadRequestException("Cliente não encontrado.");
                r.Cliente = $"{idCli} - {nome}";
            }

            var itens = await _repo.GetItensAsync(ini, fim, idCli, ct);
            var analisados = itens.Select(i => (Item: i, Prazo: ParsePrazo(i.NossoPrazo))).ToList();

            for (var m = m0; m <= m1; m = m.AddMonths(1))
            {
                var doMes = analisados.Where(x => x.Item.Emissao.Year == m.Year && x.Item.Emissao.Month == m.Month).ToList();
                var atras = doMes.Count(x => x.Prazo.HasValue && x.Item.Emissao > x.Prazo.Value);
                var indice = Pct(atras, doMes.Count);
                r.Meses.Add(new PrazoEntregaMesDto
                {
                    Mes = m.ToString("MM/yyyy", Pt),
                    Rotulo = m.ToString("MMM/yyyy", Pt).Replace(".", "").ToUpperInvariant(),
                    Fornecidos = doMes.Count,
                    Atrasados = atras,
                    SemPrazo = doMes.Count(x => !x.Prazo.HasValue),
                    Indice = indice,
                    Meta = f.Meta,
                    AtingiuMeta = indice <= f.Meta
                });
            }

            r.TotalFornecidos = itens.Count;
            r.TotalAtrasados = r.Meses.Sum(x => x.Atrasados);
            r.TotalSemPrazo = r.Meses.Sum(x => x.SemPrazo);
            r.IndiceGeral = Pct(r.TotalAtrasados, r.TotalFornecidos);
            r.AtingiuMeta = r.IndiceGeral <= f.Meta;

            r.Detalhe = analisados
                .Where(x => x.Prazo.HasValue && x.Item.Emissao > x.Prazo.Value)
                .Select(x => new PrazoEntregaDetalheDto
                {
                    Codigo = x.Item.CodigoProduto,
                    Descricao = x.Item.DescricaoProduto,
                    NumeroNota = x.Item.NumeroNota,
                    IdPedidoVenda = x.Item.IdPedidoVenda,
                    IdCliente = x.Item.IdCliente,
                    Cliente = x.Item.Cliente,
                    Emissao = x.Item.Emissao,
                    NossoPrazo = x.Prazo!.Value,
                    Dias = x.Item.Emissao.DayNumber - x.Prazo.Value.DayNumber
                })
                .OrderBy(d => d.Codigo, StringComparer.OrdinalIgnoreCase).ThenBy(d => d.NumeroNota)
                .ToList();
            return r;
        }

        public async Task<byte[]> ExportAsync(PrazoEntregaFiltroDto f, CancellationToken ct)
        {
            var r = await GetAsync(f, ct);
            if (f.Detalhe)
            {
                var colunasD = new List<Coluna<PrazoEntregaDetalheDto>>
                {
                    Coluna<PrazoEntregaDetalheDto>.Texto("Código", x => x.Codigo),
                    Coluna<PrazoEntregaDetalheDto>.Texto("Descrição", x => x.Descricao),
                    Coluna<PrazoEntregaDetalheDto>.Inteiro("NF", x => x.NumeroNota),
                    Coluna<PrazoEntregaDetalheDto>.Inteiro("Pedido", x => x.IdPedidoVenda),
                    Coluna<PrazoEntregaDetalheDto>.Texto("Cliente", x => x.Cliente),
                    Coluna<PrazoEntregaDetalheDto>.Data("Emissão", x => x.Emissao),
                    Coluna<PrazoEntregaDetalheDto>.Data("Nosso prazo", x => x.NossoPrazo),
                    Coluna<PrazoEntregaDetalheDto>.Inteiro("Dias de atraso", x => x.Dias)
                };
                return RelatorioExcel.Gerar("Itens atrasados", colunasD, r.Detalhe);
            }

            var colunas = new List<Coluna<PrazoEntregaMesDto>>
            {
                Coluna<PrazoEntregaMesDto>.Texto("Mês", x => x.Rotulo),
                Coluna<PrazoEntregaMesDto>.Inteiro("Fornecidos", x => x.Fornecidos),
                Coluna<PrazoEntregaMesDto>.Inteiro("Atrasados", x => x.Atrasados),
                Coluna<PrazoEntregaMesDto>.Inteiro("Sem prazo", x => x.SemPrazo),
                Coluna<PrazoEntregaMesDto>.Decimal("Índice atraso %", x => x.Indice),
                Coluna<PrazoEntregaMesDto>.Decimal("Meta %", x => x.Meta),
                Coluna<PrazoEntregaMesDto>.Texto("Meta", x => x.AtingiuMeta ? "Atingida" : "Não atingida")
            };
            var totais = new object?[] { "TOTAL", r.TotalFornecidos, r.TotalAtrasados, r.TotalSemPrazo, r.IndiceGeral, r.Meta };
            return RelatorioExcel.Gerar("Prazo de entrega", colunas, r.Meses, totais);
        }
    }
}
