using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.ClienteDiaPagamento;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class ClientesDiaPagamentoService : IClientesDiaPagamentoService
    {
        private readonly IClientesDiaPagamentoRepository _repo;
        private readonly ICurrentUserService _currentUser;

        public ClientesDiaPagamentoService(IClientesDiaPagamentoRepository repo, ICurrentUserService currentUser)
        {
            _repo = repo;
            _currentUser = currentUser;
        }

        public Task<ClienteDiaPagamentoDto?> GetAsync(int idCliente, CancellationToken ct)
            => _repo.GetByClienteAsync(idCliente, ct);

        public async Task UpsertAsync(int idCliente, ClienteDiaPagamentoUpdateDto dto, CancellationToken ct)
        {
            if (dto.DiaSemana < 1 || dto.DiaSemana > 7)
                throw new BadRequestException("Dia da semana deve estar entre 1 (domingo) e 7 (sábado).");
            if (!await _repo.ClienteExisteAsync(idCliente, ct))
                throw new BadRequestException("Cliente não encontrado.");

            var e = await _repo.GetTrackedAsync(idCliente, ct);
            if (e is null)
            {
                e = new ClienteDiaPagamento { IdCliente = idCliente, DiaSemana = (byte)dto.DiaSemana };
                e.EnsureCreationAudit(_currentUser);
                await _repo.AddAsync(e, ct);
            }
            else
            {
                e.DiaSemana = (byte)dto.DiaSemana;
                e.EnsureUpdateAudit(_currentUser);
            }
            await _repo.SaveAsync(ct);
        }

        public async Task DeleteAsync(int idCliente, CancellationToken ct)
        {
            var e = await _repo.GetTrackedAsync(idCliente, ct)
                ?? throw new KeyNotFoundException("Dia de pagamento não cadastrado para o cliente.");
            _repo.Remove(e);
            await _repo.SaveAsync(ct);
        }
    }
}
