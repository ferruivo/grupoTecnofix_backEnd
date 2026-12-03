using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.TituloReceber;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface ITitulosReceberService
    {
        Task<PagedResult<TituloReceberListDto>> GetPagedAsync(int page, int pageSize, string? search, string? status, CancellationToken ct);
        Task<TituloReceberDetalheDto> GetByIdAsync(int id, CancellationToken ct);
        Task<int> CreateAsync(TituloReceberCreateDto dto, CancellationToken ct);
        Task UpdateAsync(int id, TituloReceberUpdateDto dto, CancellationToken ct);
        Task CancelAsync(int id, CancellationToken ct);
        Task<byte[]> ExportListToExcelAsync(string? search, string? status, CancellationToken ct);

        Task<PagedResult<ParcelaReceberListDto>> GetParcelasPagedAsync(int page, int pageSize, int? idCliente, string? status, DateOnly? vencimentoDe, DateOnly? vencimentoAte, CancellationToken ct);
        Task<List<BaixaReceberItemDto>> GetBaixasAsync(int idParcela, CancellationToken ct);

        Task BaixarAsync(int idParcela, BaixaReceberDto dto, CancellationToken ct = default);
        Task BaixarLoteAsync(IEnumerable<int> idsParcela, DateOnly dataPagamento, int idContaBancaria, CancellationToken ct = default);
        /// <summary>Baixa do retorno bancario (Origem RETORNO) dentro de transacao externa; sem save. Null = aplicada; texto = divergencia.</summary>
        Task<string?> BaixarPorRetornoAsync(Models.ParcelaReceber parcela, Models.Retorno retorno, decimal valorPago, decimal juros, decimal desconto,
            DateOnly dataPagamento, DateTime dataBaixa, CancellationToken ct = default);
        Task RecalcularTitulosAsync(IEnumerable<int> idsTitulo, CancellationToken ct = default);
        Task EstornarAsync(int idBaixa, string motivo, CancellationToken ct = default);
        Task<decimal> CalcularSugestaoAsync(int idParcela, DateOnly dataPagamento, CancellationToken ct = default);
    }
}
