using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IVendasSegmentoService
    {
        Task<VendasSegmentoDto> GetAsync(VendasSegmentoFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(VendasSegmentoFiltroDto filtro, CancellationToken ct);
    }
}
