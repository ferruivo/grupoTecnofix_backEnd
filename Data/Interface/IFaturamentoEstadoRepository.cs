using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IFaturamentoEstadoRepository
    {
        Task<List<FaturamentoEstadoNotaDto>> GetNotasAsync(FaturamentoEstadoFiltroDto filtro, CancellationToken ct);
    }
}
