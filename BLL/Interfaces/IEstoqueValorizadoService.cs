using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IEstoqueValorizadoService
    {
        Task<EstoqueValorizadoDto> GetValorizadoAsync(EstoqueValorizadoFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportValorizadoAsync(EstoqueValorizadoFiltroDto filtro, CancellationToken ct);
        Task<LotesPorGrupoDto> GetLotesPorGrupoAsync(string? grupo, CancellationToken ct);
        Task<byte[]> ExportLotesPorGrupoAsync(string? grupo, CancellationToken ct);
    }
}
