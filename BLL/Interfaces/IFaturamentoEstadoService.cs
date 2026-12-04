using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IFaturamentoEstadoService
    {
        Task<FaturamentoEstadoDto> GetAsync(FaturamentoEstadoFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(FaturamentoEstadoFiltroDto filtro, CancellationToken ct);
    }
}
