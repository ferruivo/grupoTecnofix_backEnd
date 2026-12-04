using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class FechamentoNotaService : IFechamentoNotaService
    {
        private readonly IFechamentoNotaRepository _repo;

        public FechamentoNotaService(IFechamentoNotaRepository repo) => _repo = repo;

        public async Task<FechamentoNotaDto> GetAsync(FechamentoNotaFiltroDto filtro, CancellationToken ct)
        {
            if (filtro.DataInicio.HasValue && filtro.DataFim.HasValue && filtro.DataInicio.Value.Date > filtro.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");

            var itens = await _repo.GetNotasAsync(filtro, ct);
            return new FechamentoNotaDto
            {
                Itens = itens,
                Totais = new FechamentoNotaTotaisDto
                {
                    QtdNotas = itens.Count,
                    QtdClientes = itens.Where(i => i.IdCliente.HasValue).Select(i => i.IdCliente).Distinct().Count(),
                    ValorProdutos = itens.Sum(i => i.ValorProdutos),
                    ValorFrete = itens.Sum(i => i.ValorFrete),
                    ValorIcms = itens.Sum(i => i.ValorIcms),
                    ValorIcmsSt = itens.Sum(i => i.ValorIcmsSt),
                    ValorIpi = itens.Sum(i => i.ValorIpi),
                    ValorPis = itens.Sum(i => i.ValorPis),
                    ValorCofins = itens.Sum(i => i.ValorCofins),
                    ValorNota = itens.Sum(i => i.ValorNota)
                }
            };
        }

        public async Task<byte[]> ExportAsync(FechamentoNotaFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetAsync(filtro, ct);
            var t = r.Totais;
            var colunas = new List<Coluna<FechamentoNotaItemDto>>
            {
                Coluna<FechamentoNotaItemDto>.Inteiro("NF", x => x.NumeroNota),
                Coluna<FechamentoNotaItemDto>.Inteiro("Série", x => x.Serie),
                Coluna<FechamentoNotaItemDto>.Data("Emissão", x => x.DataEmissao),
                Coluna<FechamentoNotaItemDto>.Inteiro("Cód. Cliente", x => x.IdCliente),
                Coluna<FechamentoNotaItemDto>.Texto("Cliente", x => x.Cliente),
                Coluna<FechamentoNotaItemDto>.Texto("CFOP", x => x.Cfop),
                Coluna<FechamentoNotaItemDto>.Decimal("Produtos", x => x.ValorProdutos),
                Coluna<FechamentoNotaItemDto>.Decimal("Frete", x => x.ValorFrete),
                Coluna<FechamentoNotaItemDto>.Decimal("ICMS", x => x.ValorIcms),
                Coluna<FechamentoNotaItemDto>.Decimal("ICMS ST", x => x.ValorIcmsSt),
                Coluna<FechamentoNotaItemDto>.Decimal("IPI", x => x.ValorIpi),
                Coluna<FechamentoNotaItemDto>.Decimal("PIS", x => x.ValorPis),
                Coluna<FechamentoNotaItemDto>.Decimal("COFINS", x => x.ValorCofins),
                Coluna<FechamentoNotaItemDto>.Decimal("Valor NF", x => x.ValorNota)
            };
            var totais = new object?[]
            {
                t.QtdNotas, null, null, null, "TOTAL", null,
                t.ValorProdutos, t.ValorFrete, t.ValorIcms, t.ValorIcmsSt, t.ValorIpi, t.ValorPis, t.ValorCofins, t.ValorNota
            };
            return RelatorioExcel.Gerar("Fechamento por NF", colunas, r.Itens, totais);
        }
    }
}
