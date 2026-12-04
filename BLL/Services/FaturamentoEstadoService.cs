using ClosedXML.Excel;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class FaturamentoEstadoService : IFaturamentoEstadoService
    {
        private readonly IFaturamentoEstadoRepository _repo;

        public FaturamentoEstadoService(IFaturamentoEstadoRepository repo) => _repo = repo;

        public async Task<FaturamentoEstadoDto> GetAsync(FaturamentoEstadoFiltroDto filtro, CancellationToken ct)
        {
            if (filtro.DataInicio.HasValue && filtro.DataFim.HasValue && filtro.DataInicio.Value.Date > filtro.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");

            var notas = await _repo.GetNotasAsync(filtro, ct);
            var totalNota = notas.Sum(n => n.ValorNota);
            var itens = notas
                .GroupBy(n => n.Uf)
                .Select(g =>
                {
                    var valor = g.Sum(x => x.ValorNota);
                    return new FaturamentoEstadoItemDto
                    {
                        Uf = g.Key,
                        QtdNotas = g.Count(),
                        QtdClientes = g.Select(x => x.IdCliente).Distinct().Count(),
                        ValorProdutos = g.Sum(x => x.ValorProdutos),
                        ValorNota = valor,
                        Percentual = totalNota == 0 ? 0 : Math.Round(valor / totalNota * 100, 2)
                    };
                })
                .OrderByDescending(i => i.ValorNota).ThenBy(i => i.Uf)
                .ToList();

            var cidades = notas
                .GroupBy(n => new { n.Uf, n.IdMunicipio, n.Cidade })
                .Select(g =>
                {
                    var valor = g.Sum(x => x.ValorNota);
                    return new FaturamentoEstadoCidadeDto
                    {
                        Uf = g.Key.Uf,
                        IdMunicipio = g.Key.IdMunicipio,
                        Cidade = g.Key.Cidade,
                        QtdNotas = g.Count(),
                        QtdClientes = g.Select(x => x.IdCliente).Distinct().Count(),
                        ValorProdutos = g.Sum(x => x.ValorProdutos),
                        ValorNota = valor,
                        Percentual = totalNota == 0 ? 0 : Math.Round(valor / totalNota * 100, 2)
                    };
                })
                .OrderBy(c => c.Uf).ThenByDescending(c => c.ValorNota).ThenBy(c => c.Cidade)
                .ToList();

            return new FaturamentoEstadoDto
            {
                Itens = itens,
                Cidades = cidades,
                Totais = new FaturamentoEstadoTotaisDto
                {
                    QtdUfs = itens.Count,
                    QtdNotas = notas.Count,
                    QtdClientes = notas.Select(n => n.IdCliente).Distinct().Count(),
                    ValorProdutos = notas.Sum(n => n.ValorProdutos),
                    ValorNota = totalNota
                }
            };
        }

        public async Task<byte[]> ExportAsync(FaturamentoEstadoFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetAsync(filtro, ct);
            var t = r.Totais;
            var colunas = new List<Coluna<FaturamentoEstadoItemDto>>
            {
                Coluna<FaturamentoEstadoItemDto>.Texto("UF", x => x.Uf),
                Coluna<FaturamentoEstadoItemDto>.Inteiro("Notas", x => x.QtdNotas),
                Coluna<FaturamentoEstadoItemDto>.Inteiro("Clientes", x => x.QtdClientes),
                Coluna<FaturamentoEstadoItemDto>.Decimal("Produtos", x => x.ValorProdutos),
                Coluna<FaturamentoEstadoItemDto>.Decimal("Valor NF", x => x.ValorNota),
                Coluna<FaturamentoEstadoItemDto>.Decimal("%", x => x.Percentual)
            };
            var totais = new object?[] { "TOTAL", t.QtdNotas, t.QtdClientes, t.ValorProdutos, t.ValorNota, t.ValorNota == 0 ? 0m : 100m };
            var abaUf = RelatorioExcel.Gerar("Faturamento por Estado", colunas, r.Itens, totais);

            var colunasCidade = new List<Coluna<FaturamentoEstadoCidadeDto>>
            {
                Coluna<FaturamentoEstadoCidadeDto>.Texto("UF", x => x.Uf),
                Coluna<FaturamentoEstadoCidadeDto>.Texto("Cidade", x => x.Cidade),
                Coluna<FaturamentoEstadoCidadeDto>.Inteiro("Notas", x => x.QtdNotas),
                Coluna<FaturamentoEstadoCidadeDto>.Inteiro("Clientes", x => x.QtdClientes),
                Coluna<FaturamentoEstadoCidadeDto>.Decimal("Produtos", x => x.ValorProdutos),
                Coluna<FaturamentoEstadoCidadeDto>.Decimal("Valor NF", x => x.ValorNota),
                Coluna<FaturamentoEstadoCidadeDto>.Decimal("%", x => x.Percentual)
            };
            var totaisCidade = new object?[] { "TOTAL", null, t.QtdNotas, t.QtdClientes, t.ValorProdutos, t.ValorNota, t.ValorNota == 0 ? 0m : 100m };
            var abaCidade = RelatorioExcel.Gerar("Por cidade", colunasCidade, r.Cidades, totaisCidade);

            // Junta as duas abas em um unico arquivo (RelatorioExcel gera 1 aba por chamada).
            using var msUf = new MemoryStream(abaUf);
            using var msCid = new MemoryStream(abaCidade);
            using var wb = new XLWorkbook(msUf);
            using var wbCid = new XLWorkbook(msCid);
            wbCid.Worksheet(1).CopyTo(wb, "Por cidade");
            using var saida = new MemoryStream();
            wb.SaveAs(saida);
            return saida.ToArray();
        }
    }
}
