using GrupoTecnofix_Api.Dtos.ClienteDiaPagamento;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IClientesDiaPagamentoRepository
    {
        Task<ClienteDiaPagamentoDto?> GetByClienteAsync(int idCliente, CancellationToken ct);
        /// <summary>Registro rastreado (primeira linha do cliente).</summary>
        Task<ClienteDiaPagamento?> GetTrackedAsync(int idCliente, CancellationToken ct);
        Task<bool> ClienteExisteAsync(int idCliente, CancellationToken ct);
        Task AddAsync(ClienteDiaPagamento e, CancellationToken ct);
        void Remove(ClienteDiaPagamento e);
        Task SaveAsync(CancellationToken ct);
    }
}
