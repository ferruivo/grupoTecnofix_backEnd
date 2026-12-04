using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IIqfService
    {
        Task<IqfGeralDto> GetGeralAsync(IqfFiltroDto filtro, CancellationToken ct);
        Task<IqfIndividualDto> GetIndividualAsync(IqfFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportGeralAsync(IqfFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportIndividualAsync(IqfFiltroDto filtro, CancellationToken ct);
    }
}
