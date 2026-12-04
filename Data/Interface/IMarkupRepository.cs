using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IMarkupRepository
    {
        /// <summary>Uma linha por item de NF de venda no periodo (CustoUnitario nulo = sem cadeia de custo).</summary>
        Task<List<MarkupItemDto>> GetItensAsync(DateTime inicio, DateTime fim, int? idVendedor, CancellationToken ct);
    }
}
