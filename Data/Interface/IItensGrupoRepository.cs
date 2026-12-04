using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IItensGrupoRepository
    {
        Task<List<FechamentoItemSinteticoDto>> GetFechamentoItemSinteticoAsync(ItensGrupoFiltroDto f, CancellationToken ct);
        Task<List<FechamentoItemAnaliticoDto>> GetFechamentoItemAnaliticoAsync(ItensGrupoFiltroDto f, CancellationToken ct);
        Task<List<FechamentoGrupoItemDto>> GetFechamentoGrupoAsync(ItensGrupoFiltroDto f, CancellationToken ct);
        Task<List<VendasGrupoItemDto>> GetVendasGrupoAsync(ItensGrupoFiltroDto f, CancellationToken ct);
        Task<List<GrupoProdutoLookupDto>> GetGruposAsync(CancellationToken ct);
    }
}
