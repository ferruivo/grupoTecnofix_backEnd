using GrupoTecnofix_Api.Dtos.ClienteDiaPagamento;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IClientesDiaPagamentoService
    {
        /// <summary>null quando o cliente nao tem dia de pagamento cadastrado.</summary>
        Task<ClienteDiaPagamentoDto?> GetAsync(int idCliente, CancellationToken ct);
        Task UpsertAsync(int idCliente, ClienteDiaPagamentoUpdateDto dto, CancellationToken ct);
        Task DeleteAsync(int idCliente, CancellationToken ct);
    }
}
