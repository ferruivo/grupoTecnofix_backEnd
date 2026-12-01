using GrupoTecnofix_Api.Dtos.Estoque;

namespace GrupoTecnofix_Api.Data.Interface
{
    /// <summary>
    /// Liberação por LOTE (vendedor). Não toca em etiquetas.
    /// Erros: InvalidOperationException (422), KeyNotFoundException (404).
    /// </summary>
    public interface ILiberacaoLoteRepository
    {
        Task<LiberarPendenteResponseDto> LiberarAsync(LiberarPendenteRequestDto dto, string usuario, CancellationToken ct);
        Task<EstornarLiberacaoResponseDto> EstornarAsync(EstornarLiberacaoRequestDto dto, CancellationToken ct);
        Task<List<LoteDisponivelDto>> GetLotesDisponiveisAsync(int idProduto, int? idCliente, CancellationToken ct);
    }
}
