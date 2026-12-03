using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.ClienteDiaPagamento;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class ClientesDiaPagamentoRepository : IClientesDiaPagamentoRepository
    {
        private readonly AppDbContext _db;

        public ClientesDiaPagamentoRepository(AppDbContext db) => _db = db;

        public Task<ClienteDiaPagamentoDto?> GetByClienteAsync(int idCliente, CancellationToken ct)
            => _db.ClienteDiaPagamentos.AsNoTracking()
                .Where(x => x.IdCliente == idCliente).OrderBy(x => x.IdClienteDiaPagamento)
                .Select(x => new ClienteDiaPagamentoDto { IdCliente = x.IdCliente, DiaSemana = x.DiaSemana })
                .FirstOrDefaultAsync(ct);

        public Task<ClienteDiaPagamento?> GetTrackedAsync(int idCliente, CancellationToken ct)
            => _db.ClienteDiaPagamentos.Where(x => x.IdCliente == idCliente)
                .OrderBy(x => x.IdClienteDiaPagamento).FirstOrDefaultAsync(ct);

        public Task<bool> ClienteExisteAsync(int idCliente, CancellationToken ct)
            => _db.Clientes.AsNoTracking().AnyAsync(c => c.IdCliente == idCliente, ct);

        public async Task AddAsync(ClienteDiaPagamento e, CancellationToken ct)
            => await _db.ClienteDiaPagamentos.AddAsync(e, ct);

        public void Remove(ClienteDiaPagamento e) => _db.ClienteDiaPagamentos.Remove(e);

        public async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
                                               && (sql.Number == 2601 || sql.Number == 2627))
            {
                throw new ConflictException("Dia de pagamento já cadastrado para este cliente, recarregue.");
            }
        }
    }
}
