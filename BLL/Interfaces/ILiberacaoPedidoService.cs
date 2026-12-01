using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Estoque;
using GrupoTecnofix_Api.Dtos.PedidoVenda;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    /// <summary>Liberação por lote (vendedor) e ordem de expedição.</summary>
    public interface ILiberacaoPedidoService
    {
        Task<PagedResult<PedidoVendaPendenteItemDto>> GetPendentesLiberacaoAsync(int idCliente, int page, int pageSize, CancellationToken ct);

        Task<List<LoteDisponivelDto>> GetLotesDisponiveisAsync(int idProduto, int? idCliente, CancellationToken ct);

        /// <exception cref="InvalidOperationException">422</exception>
        /// <exception cref="KeyNotFoundException">404</exception>
        Task<LiberarPendenteResponseDto> LiberarPendenteAsync(LiberarPendenteRequestDto dto, CancellationToken ct);

        Task<List<LiberacaoAlocacoesDto>> GetAlocacoesLiberadasAsync(int idPedidoVenda, int? item, CancellationToken ct);

        Task<EstornarLiberacaoResponseDto> EstornarLiberacaoAsync(EstornarLiberacaoRequestDto dto, CancellationToken ct);

        /// <param name="separado">false = consumos Liberado (ordem de expedição); true = Separado (itens a faturar).</param>
        Task<ExpedicaoConsumoLoteDto?> GetExpedicaoConsumoLoteAsync(int idCliente, bool separado, CancellationToken ct);
    }
}
