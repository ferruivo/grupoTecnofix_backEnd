using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Estoque;
using GrupoTecnofix_Api.Dtos.PedidoVenda;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class LiberacaoPedidoService : ILiberacaoPedidoService
    {
        private readonly IPedidoVendaRepository _repo;
        private readonly ICurrentUserService _currentUser;
        private readonly ILiberacaoLoteRepository _loteRepo;

        public LiberacaoPedidoService(
            IPedidoVendaRepository repo,
            ICurrentUserService currentUser,
            ILiberacaoLoteRepository loteRepo)
        {
            _repo = repo;
            _currentUser = currentUser;
            _loteRepo = loteRepo;
        }

        public async Task<PagedResult<PedidoVendaPendenteItemDto>> GetPendentesLiberacaoAsync(
            int idCliente,
            int page,
            int pageSize,
            CancellationToken ct)
        {
            if (idCliente <= 0)
                throw new ArgumentException("Cliente inválido.");

            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;

            return await _repo.GetPendentesLiberacaoAsync(idCliente, page, pageSize, ct);
        }

        public async Task<List<LoteDisponivelDto>> GetLotesDisponiveisAsync(int idProduto, int? idCliente, CancellationToken ct)
        {
            if (idProduto <= 0)
                throw new ArgumentException("Produto inválido.");

            if (idCliente.HasValue && idCliente.Value <= 0)
                throw new ArgumentException("Cliente inválido.");

            return await _loteRepo.GetLotesDisponiveisAsync(idProduto, idCliente, ct);
        }

        public async Task<LiberarPendenteResponseDto> LiberarPendenteAsync(LiberarPendenteRequestDto dto,CancellationToken ct)
        {
            if (dto is null)
                throw new InvalidOperationException("Dados da liberação não informados.");

            if (dto.IdPedidoVenda <= 0)
                throw new InvalidOperationException("Pedido de venda inválido.");

            if (dto.Item <= 0)
                throw new InvalidOperationException("Item inválido.");

            if (dto.IdProduto <= 0)
                throw new InvalidOperationException("Produto inválido.");

            if (dto.Alocacoes is null || dto.Alocacoes.Count == 0)
                throw new InvalidOperationException("Informe ao menos um lote.");

            return await _loteRepo.LiberarAsync(dto, _currentUser.GetUsuarioLogadoId().ToString(), ct);
        }

        public async Task<List<LiberacaoAlocacoesDto>> GetAlocacoesLiberadasAsync(
    int idPedidoVenda,
    int? item,
    CancellationToken ct)
        {
            if (idPedidoVenda <= 0)
                throw new ArgumentException("Pedido de venda inválido.");

            return await _repo.GetAlocacoesLiberadasAsync(idPedidoVenda, item, ct);
        }

        public async Task<EstornarLiberacaoResponseDto> EstornarLiberacaoAsync(
            EstornarLiberacaoRequestDto dto,
            CancellationToken ct)
        {
            if (dto is null)
                throw new InvalidOperationException("Dados do estorno não informados.");

            if (dto.IdPedidoVenda <= 0)
                throw new InvalidOperationException("Pedido de venda inválido.");

            if (dto.Item <= 0)
                throw new InvalidOperationException("Item inválido.");

            if (dto.IdLote <= 0)
                throw new InvalidOperationException("Lote inválido.");

            if (dto.Quantidade.HasValue && dto.Quantidade.Value <= 0)
                throw new InvalidOperationException("A quantidade deve ser maior que zero.");

            return await _loteRepo.EstornarAsync(dto, ct);
        }

        public Task<ExpedicaoConsumoLoteDto?> GetExpedicaoConsumoLoteAsync(int idCliente, bool separado, CancellationToken ct)
        {
            return _repo.GetExpedicaoConsumoLoteAsync(idCliente, separado ? ConsumoLoteStatus.Separado : ConsumoLoteStatus.Liberado, ct);
        }
    }
}
