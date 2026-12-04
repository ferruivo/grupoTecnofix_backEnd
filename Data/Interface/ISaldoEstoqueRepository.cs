using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface ISaldoEstoqueRepository
    {
        Task<List<SaldoEstoqueItemDto>> GetSaldoAsync(SaldoEstoqueFiltroDto filtro, CancellationToken ct);
        Task<List<ConsultaLoteItemDto>> GetLotesAsync(ConsultaLoteFiltroDto filtro, CancellationToken ct);
    }
}
