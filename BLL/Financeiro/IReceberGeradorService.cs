using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Financeiro;

namespace GrupoTecnofix_Api.BLL.Financeiro
{
    public record ResultadoGeracao(bool Gerou, bool JaExistia, bool Ignorada, int? PendenciaId, int? IdTituloReceber);

    public interface IReceberGeradorService
    {
        /// <summary>Gera titulo+parcelas da NF autorizada. Idempotente. Falha de negocio grava PendenciaFinanceira (nao lanca).</summary>
        Task<ResultadoGeracao> GerarDaNotaAsync(long idNotaFiscal, CancellationToken ct = default);
        Task CancelarParcelasEmAbertoAsync(long idNotaFiscal, CancellationToken ct = default);
        Task<bool> TemParcelaBaixadaAsync(long idNotaFiscal, CancellationToken ct = default);

        // Hooks do NotaFiscalService
        Task AoAutorizarAsync(long idNotaFiscal);
        Task AntesDeCancelarAsync(long idNotaFiscal);
        Task AposCancelarAsync(long idNotaFiscal, bool eventoExterno);

        Task<PagedResult<PendenciaFinanceiraListDto>> GetPendenciasPagedAsync(int page, int pageSize, string? tipo, bool? resolvida, CancellationToken ct);
    }
}
