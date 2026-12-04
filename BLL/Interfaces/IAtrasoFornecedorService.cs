using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IAtrasoFornecedorService
    {
        Task<AtrasoFornecedorGeralDto> GetGeralAsync(AtrasoFornecedorFiltroDto filtro, CancellationToken ct);
        Task<AtrasoFornecedorIndividualDto> GetIndividualAsync(AtrasoFornecedorFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(AtrasoFornecedorFiltroDto filtro, CancellationToken ct);
    }
}
