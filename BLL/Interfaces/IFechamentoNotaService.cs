using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IFechamentoNotaService
    {
        Task<FechamentoNotaDto> GetAsync(FechamentoNotaFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(FechamentoNotaFiltroDto filtro, CancellationToken ct);
    }
}
