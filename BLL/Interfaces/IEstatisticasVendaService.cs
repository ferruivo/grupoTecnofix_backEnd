using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IEstatisticasVendaService
    {
        Task<EstatisticaClientesDto> GetPorClienteAsync(EstatisticaClientesFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportPorClienteAsync(EstatisticaClientesFiltroDto filtro, CancellationToken ct);
        Task<EstatisticaClientesDto> GetPorVendedorAsync(EstatisticaClientesFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportPorVendedorAsync(EstatisticaClientesFiltroDto filtro, CancellationToken ct);
        Task<EstatisticaPeriodoDto> GetPorPeriodoAsync(EstatisticaPeriodoFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportPorPeriodoAsync(EstatisticaPeriodoFiltroDto filtro, CancellationToken ct);
    }
}
