using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IKardexVendaService
    {
        Task<KardexVendaDto> GetAsync(KardexVendaFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(KardexVendaFiltroDto filtro, CancellationToken ct);
    }
}
