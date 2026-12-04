using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IFechamentoNotaRepository
    {
        Task<List<FechamentoNotaItemDto>> GetNotasAsync(FechamentoNotaFiltroDto filtro, CancellationToken ct);
    }
}
