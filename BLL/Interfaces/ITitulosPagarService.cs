using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.TituloPagar;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface ITitulosPagarService
    {
        Task<PagedResult<TituloPagarListDto>> GetPagedAsync(int page, int pageSize, TituloPagarFiltro filtro, CancellationToken ct);
        Task<TituloPagarDetalheDto> GetByIdAsync(int id, CancellationToken ct);
        Task<int> CreateAsync(TituloPagarCreateDto dto, CancellationToken ct);
        Task UpdateAsync(int id, TituloPagarUpdateDto dto, CancellationToken ct);
        Task CancelAsync(int id, CancellationToken ct);
        Task<byte[]> ExportListToExcelAsync(TituloPagarFiltro filtro, CancellationToken ct);

        Task<PagedResult<ParcelaPagarListDto>> GetParcelasPagedAsync(int page, int pageSize, TituloPagarFiltro filtro, CancellationToken ct);
        Task<List<BaixaPagarItemDto>> GetBaixasAsync(int idParcela, CancellationToken ct);

        Task BaixarAsync(int idParcela, BaixaPagarDto dto, CancellationToken ct = default);
        Task BaixarLoteAsync(IEnumerable<int> idsParcela, DateOnly dataPagamento, int? idContaBancaria, CancellationToken ct = default);
        Task EstornarAsync(int idBaixa, string motivo, CancellationToken ct = default);
    }
}
