using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IGraficosVendasRepository
    {
        /// <summary>Vendas (NF de venda: AUTORIZADA + SAIDA + CFOP Venda='S', destinatario cliente) agrupadas por data de emissao.</summary>
        Task<List<VendaDiaDto>> GetVendasPorDiaAsync(DateOnly ini, DateOnly fim, int? idCliente, CancellationToken ct);

        /// <summary>Nome do cliente (Nome ou Fantasia) ou nulo se nao existir.</summary>
        Task<string?> GetNomeClienteAsync(int idCliente, CancellationToken ct);
    }
}
