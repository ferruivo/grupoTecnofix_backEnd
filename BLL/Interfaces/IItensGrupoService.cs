using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IItensGrupoService
    {
        Task<FechamentoItemDto> GetFechamentoItemAsync(ItensGrupoFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportFechamentoItemAsync(ItensGrupoFiltroDto filtro, CancellationToken ct);
        Task<FechamentoGrupoDto> GetFechamentoGrupoAsync(ItensGrupoFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportFechamentoGrupoAsync(ItensGrupoFiltroDto filtro, CancellationToken ct);
        Task<VendasGrupoDto> GetVendasGrupoAsync(ItensGrupoFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportVendasGrupoAsync(ItensGrupoFiltroDto filtro, CancellationToken ct);
        Task<List<GrupoProdutoLookupDto>> GetGruposAsync(CancellationToken ct);
    }
}
