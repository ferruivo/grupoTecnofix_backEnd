using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IEstatisticasVendaRepository
    {
        Task<List<EstatisticaNotaDto>> GetNotasVendaAsync(DateTime? dataInicio, DateTime? dataFim, int? idVendedor, CancellationToken ct);
    }
}
