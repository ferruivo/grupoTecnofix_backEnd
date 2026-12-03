using GrupoTecnofix_Api.Dtos.Financeiro;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IFluxoFinanceiroService
    {
        Task<FluxoDto> GetAsync(FluxoFiltro f, CancellationToken ct = default);
        Task<byte[]> ExportFluxoToExcelAsync(FluxoFiltro f, CancellationToken ct = default);
        Task<ResumoTitulosDto> GetResumoAsync(bool receber, ResumoTitulosFiltro f, CancellationToken ct = default);
        Task<byte[]> ResumoPdfAsync(bool receber, ResumoTitulosFiltro f, CancellationToken ct = default);
        Task<byte[]> ResumoExcelAsync(bool receber, ResumoTitulosFiltro f, CancellationToken ct = default);
    }
}
