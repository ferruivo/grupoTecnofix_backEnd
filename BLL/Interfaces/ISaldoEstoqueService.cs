using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface ISaldoEstoqueService
    {
        Task<SaldoEstoqueDto> GetSaldoAsync(SaldoEstoqueFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportSaldoAsync(SaldoEstoqueFiltroDto filtro, CancellationToken ct);
        Task<ConsultaLoteDto> GetLotesAsync(ConsultaLoteFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportLotesAsync(ConsultaLoteFiltroDto filtro, CancellationToken ct);
    }
}
