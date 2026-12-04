using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class DevolucaoComprasService : IDevolucaoComprasService
    {
        private readonly IDevolucaoComprasRepository _repo;

        public DevolucaoComprasService(IDevolucaoComprasRepository repo) => _repo = repo;

        public async Task<DevolucaoComprasDto> GetAsync(DevolucaoComprasFiltroDto filtro, CancellationToken ct)
        {
            if (filtro.DataInicio.HasValue && filtro.DataFim.HasValue && filtro.DataInicio.Value.Date > filtro.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");

            var itens = await _repo.GetItensAsync(filtro, ct);
            return new DevolucaoComprasDto
            {
                Itens = itens,
                Totais = new DevolucaoComprasTotaisDto
                {
                    QtdNotas = itens.Count,
                    QtdFornecedores = itens.Where(i => i.IdFornecedor.HasValue).Select(i => i.IdFornecedor).Distinct().Count(),
                    ValorProdutos = itens.Sum(i => i.ValorProdutos),
                    ValorIcms = itens.Sum(i => i.ValorIcms),
                    ValorIpi = itens.Sum(i => i.ValorIpi),
                    ValorNota = itens.Sum(i => i.ValorNota)
                }
            };
        }

        public async Task<byte[]> ExportAsync(DevolucaoComprasFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetAsync(filtro, ct);
            var t = r.Totais;
            var colunas = new List<Coluna<DevolucaoComprasItemDto>>
            {
                Coluna<DevolucaoComprasItemDto>.Inteiro("NF", x => x.NumeroNota),
                Coluna<DevolucaoComprasItemDto>.Inteiro("Série", x => x.Serie),
                Coluna<DevolucaoComprasItemDto>.Data("Emissão", x => x.DataEmissao),
                Coluna<DevolucaoComprasItemDto>.Inteiro("Cód. Fornecedor", x => x.IdFornecedor),
                Coluna<DevolucaoComprasItemDto>.Texto("Fornecedor", x => x.Fornecedor),
                Coluna<DevolucaoComprasItemDto>.Texto("CFOP", x => x.Cfop),
                Coluna<DevolucaoComprasItemDto>.Texto("NF origem", x => x.NfOrigem),
                Coluna<DevolucaoComprasItemDto>.Decimal("Produtos", x => x.ValorProdutos),
                Coluna<DevolucaoComprasItemDto>.Decimal("ICMS", x => x.ValorIcms),
                Coluna<DevolucaoComprasItemDto>.Decimal("IPI", x => x.ValorIpi),
                Coluna<DevolucaoComprasItemDto>.Decimal("Total devolvido", x => x.ValorNota)
            };
            var totais = new object?[] { t.QtdNotas, null, null, null, "TOTAL", null, null, t.ValorProdutos, t.ValorIcms, t.ValorIpi, t.ValorNota };
            return RelatorioExcel.Gerar("Devoluções de compra", colunas, r.Itens, totais);
        }
    }
}
