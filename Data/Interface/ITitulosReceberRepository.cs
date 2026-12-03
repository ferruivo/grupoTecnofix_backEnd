using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.TituloReceber;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface ITitulosReceberRepository
    {
        Task<PagedResult<TituloReceberListDto>> GetListPagedAsync(int page, int pageSize, string? search, string? status, CancellationToken ct);
        Task<List<TituloReceberExcelDto>> GetListExcelAsync(string? search, string? status, CancellationToken ct);
        Task<TituloReceberDetalheDto?> GetDetalheAsync(int id, CancellationToken ct);
        Task<PagedResult<ParcelaReceberListDto>> GetParcelasPagedAsync(int page, int pageSize, int? idCliente, string? status, DateOnly? de, DateOnly? ate, CancellationToken ct);
        Task<List<BaixaReceberItemDto>> GetBaixasDaParcelaAsync(int idParcela, CancellationToken ct);

        /// <summary>Titulo rastreado com parcelas.</summary>
        Task<TituloReceber?> GetTituloAsync(int id, CancellationToken ct);
        Task<TituloReceber?> GetTituloByIdSimplesAsync(int id, CancellationToken ct);
        Task<ParcelaReceber?> GetParcelaAsync(int idParcela, CancellationToken ct);
        Task<List<ParcelaReceber>> GetParcelasByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct);
        Task<List<ParcelaReceber>> GetParcelasDoTituloAsync(int idTitulo, CancellationToken ct);
        Task<BaixaReceber?> GetBaixaAsync(int idBaixa, CancellationToken ct);
        /// <summary>Linhas da mesma operacao: mesma parcela e mesmo DataBaixa.</summary>
        Task<List<BaixaReceber>> GetBaixasDaOperacaoAsync(int idParcela, DateTime dataBaixa, CancellationToken ct);
        Task<bool> ExisteEstornoAsync(int idBaixa, CancellationToken ct);
        Task<bool> TemPagamentoAsync(int idTitulo, CancellationToken ct);
        Task<bool> ClienteExisteAsync(int idCliente, CancellationToken ct);
        Task<bool> EmpresaExisteAsync(int idEmpresa, CancellationToken ct);
        Task<bool> ContaBancariaExisteAsync(int idConta, CancellationToken ct);

        Task AddTituloAsync(TituloReceber titulo, CancellationToken ct);
        Task AddBaixasAsync(IEnumerable<BaixaReceber> baixas, CancellationToken ct);
        /// <summary>ChangeTracker.Clear(): chamar no INICIO do delegate transacional (a estrategia de retry pode reexecuta-lo).</summary>
        void ResetTracking();
        Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct);
        /// <summary>Trava (UPDLOCK, ROWLOCK) as linhas de titulo em ordem de id; no-op em provider nao relacional. Chamar dentro da transacao.</summary>
        Task LockTitulosAsync(IEnumerable<int> idsTitulo, CancellationToken ct);
        Task SaveAsync(CancellationToken ct);
    }
}
