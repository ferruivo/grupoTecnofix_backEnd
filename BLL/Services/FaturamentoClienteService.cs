using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class FaturamentoClienteService : IFaturamentoClienteService
    {
        /// <summary>Legado tinha 12 colunas de ano.</summary>
        private const int MaxAnos = 12;

        private readonly IFaturamentoClienteRepository _repo;

        public FaturamentoClienteService(IFaturamentoClienteRepository repo) => _repo = repo;

        public async Task<FaturamentoClienteDto> GetAsync(FaturamentoClienteFiltroDto filtro, CancellationToken ct)
        {
            var anoFinal = filtro.AnoFinal ?? DateTime.Today.Year;
            var anoInicial = filtro.AnoInicial ?? anoFinal;
            if (anoInicial < 1900 || anoFinal > 2999)
                throw new BadRequestException("Ano inválido.");
            if (anoInicial > anoFinal)
                throw new BadRequestException("Ano inicial não pode ser maior que o ano final.");
            if (anoFinal - anoInicial + 1 > MaxAnos)
                throw new BadRequestException($"O intervalo máximo é de {MaxAnos} anos.");

            var anos = Enumerable.Range(anoInicial, anoFinal - anoInicial + 1).ToList();
            var linhas = await _repo.GetLinhasAsync(filtro, anoInicial, anoFinal, ct);

            // Chave = produto (IdProduto); codigo/descricao vem do snapshot do item da NF (primeira ocorrencia).
            var itens = linhas
                .GroupBy(l => new { l.IdCliente, l.IdProduto })
                .Select(g =>
                {
                    var qtds = anos.Select(a => g.Where(x => x.Ano == a).Sum(x => x.Quantidade)).ToList();
                    var vals = anos.Select(a => g.Where(x => x.Ano == a).Sum(x => x.Valor)).ToList();
                    var first = g.First();
                    return new FaturamentoClienteItemDto
                    {
                        IdCliente = g.Key.IdCliente,
                        Cliente = first.Cliente,
                        IdProduto = g.Key.IdProduto,
                        Codigo = first.Codigo,
                        Descricao = first.Descricao,
                        Quantidades = qtds,
                        Valores = vals,
                        QuantidadeTotal = qtds.Sum(),
                        ValorTotal = vals.Sum()
                    };
                })
                .OrderBy(i => i.Cliente).ThenBy(i => i.Codigo)
                .ToList();

            return new FaturamentoClienteDto
            {
                Anos = anos,
                Itens = itens,
                Totais = new FaturamentoClienteTotaisDto
                {
                    QtdProdutos = itens.Select(i => i.IdProduto).Distinct().Count(),
                    Quantidades = anos.Select((_, k) => itens.Sum(i => i.Quantidades[k])).ToList(),
                    Valores = anos.Select((_, k) => itens.Sum(i => i.Valores[k])).ToList(),
                    QuantidadeTotal = itens.Sum(i => i.QuantidadeTotal),
                    ValorTotal = itens.Sum(i => i.ValorTotal)
                }
            };
        }

        public async Task<byte[]> ExportAsync(FaturamentoClienteFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetAsync(filtro, ct);
            var colunas = new List<Coluna<FaturamentoClienteItemDto>>
            {
                Coluna<FaturamentoClienteItemDto>.Texto("Cliente", x => x.Cliente),
                Coluna<FaturamentoClienteItemDto>.Texto("Código", x => x.Codigo),
                Coluna<FaturamentoClienteItemDto>.Texto("Produto", x => x.Descricao)
            };
            var totais = new List<object?> { "TOTAL", null, null };
            for (var k = 0; k < r.Anos.Count; k++)
            {
                var idx = k;
                colunas.Add(Coluna<FaturamentoClienteItemDto>.Decimal($"Qtd {r.Anos[k]}", x => x.Quantidades[idx]));
                totais.Add(r.Totais.Quantidades[k]);
            }
            colunas.Add(Coluna<FaturamentoClienteItemDto>.Decimal("Qtd Total", x => x.QuantidadeTotal));
            totais.Add(r.Totais.QuantidadeTotal);
            for (var k = 0; k < r.Anos.Count; k++)
            {
                var idx = k;
                colunas.Add(Coluna<FaturamentoClienteItemDto>.Decimal($"Valor {r.Anos[k]}", x => x.Valores[idx]));
                totais.Add(r.Totais.Valores[k]);
            }
            colunas.Add(Coluna<FaturamentoClienteItemDto>.Decimal("Valor Total", x => x.ValorTotal));
            totais.Add(r.Totais.ValorTotal);
            return RelatorioExcel.Gerar("Faturamento por Cliente", colunas, r.Itens, totais);
        }
    }
}
