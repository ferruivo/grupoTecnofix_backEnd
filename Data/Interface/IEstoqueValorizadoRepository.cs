using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IEstoqueValorizadoRepository
    {
        /// <summary>Lotes disponiveis (Status A/C) com saldo &gt; 0, com custo unitario do item do pedido de compra.</summary>
        Task<List<LoteSaldoLinhaDto>> GetLotesComSaldoAsync(string? grupo, int? idProduto, CancellationToken ct);
    }
}
