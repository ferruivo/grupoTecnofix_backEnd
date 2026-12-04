using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class DevolucaoVendasService : IDevolucaoVendasService
    {
        private readonly IDevolucaoVendasRepository _repo;

        public DevolucaoVendasService(IDevolucaoVendasRepository repo) => _repo = repo;

        public async Task<DevolucaoVendasDto> GetAsync(DevolucaoVendasFiltroDto filtro, CancellationToken ct)
        {
            if (filtro.DataInicio.HasValue && filtro.DataFim.HasValue && filtro.DataInicio.Value.Date > filtro.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");

            var itens = await _repo.GetItensAsync(filtro, ct);
            return new DevolucaoVendasDto
            {
                Itens = itens,
                Totais = new DevolucaoVendasTotaisDto
                {
                    QtdNotas = itens.Count,
                    QtdClientes = itens.Where(i => i.IdCliente.HasValue).Select(i => i.IdCliente).Distinct().Count(),
                    ValorProdutos = itens.Sum(i => i.ValorProdutos),
                    ValorIcms = itens.Sum(i => i.ValorIcms),
                    ValorIpi = itens.Sum(i => i.ValorIpi),
                    ValorNota = itens.Sum(i => i.ValorNota)
                }
            };
        }

        public async Task<byte[]> ExportAsync(DevolucaoVendasFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetAsync(filtro, ct);
            var t = r.Totais;
            var colunas = new List<Coluna<DevolucaoVendasItemDto>>
            {
                Coluna<DevolucaoVendasItemDto>.Inteiro("NF", x => x.NumeroNota),
                Coluna<DevolucaoVendasItemDto>.Inteiro("Série", x => x.Serie),
                Coluna<DevolucaoVendasItemDto>.Data("Emissão", x => x.DataEmissao),
                Coluna<DevolucaoVendasItemDto>.Inteiro("Cód. Cliente", x => x.IdCliente),
                Coluna<DevolucaoVendasItemDto>.Texto("Cliente", x => x.Cliente),
                Coluna<DevolucaoVendasItemDto>.Texto("CFOP", x => x.Cfop),
                Coluna<DevolucaoVendasItemDto>.Texto("NF origem", x => x.NfOrigem),
                Coluna<DevolucaoVendasItemDto>.Decimal("Produtos", x => x.ValorProdutos),
                Coluna<DevolucaoVendasItemDto>.Decimal("ICMS", x => x.ValorIcms),
                Coluna<DevolucaoVendasItemDto>.Decimal("IPI", x => x.ValorIpi),
                Coluna<DevolucaoVendasItemDto>.Decimal("Total devolvido", x => x.ValorNota)
            };
            var totais = new object?[] { t.QtdNotas, null, null, null, "TOTAL", null, null, t.ValorProdutos, t.ValorIcms, t.ValorIpi, t.ValorNota };
            return RelatorioExcel.Gerar("Devoluções de venda", colunas, r.Itens, totais);
        }
    }
}
