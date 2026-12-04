using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IFaturamentoFornecedorService
    {
        Task<FaturamentoFornecedorDto> GetAsync(FaturamentoFornecedorFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(FaturamentoFornecedorFiltroDto filtro, CancellationToken ct);
    }
}
