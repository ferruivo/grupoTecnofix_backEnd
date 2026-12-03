using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Remessa;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IRemessasService
    {
        Task<PagedResult<RemessaListDto>> GetPagedAsync(int page, int pageSize, int? idConta, string? status, DateOnly? de, DateOnly? ate, CancellationToken ct);
        Task<RemessaDetalheDto> GetByIdAsync(int id, CancellationToken ct);
        Task<RemessaArquivoDto> GetArquivoAsync(int id, CancellationToken ct);
        Task<PagedResult<ParcelaElegivelDto>> GetElegiveisPagedAsync(int idConta, int page, int pageSize, CancellationToken ct);
        Task<RemessaGeradaDto> GerarAsync(int idConta, IReadOnlyList<int> idsParcela, CancellationToken ct);
        Task CancelarAsync(int idRemessa, string motivo, CancellationToken ct);
    }
}
