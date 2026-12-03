using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.TituloPagar;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface ITitulosPagarRepository
    {
        Task<PagedResult<TituloPagarListDto>> GetListPagedAsync(int page, int pageSize, TituloPagarFiltro filtro, CancellationToken ct);
        Task<List<TituloPagarExcelDto>> GetListExcelAsync(TituloPagarFiltro filtro, CancellationToken ct);
        Task<TituloPagarDetalheDto?> GetDetalheAsync(int id, CancellationToken ct);
        Task<PagedResult<ParcelaPagarListDto>> GetParcelasPagedAsync(int page, int pageSize, TituloPagarFiltro filtro, CancellationToken ct);
        Task<List<BaixaPagarItemDto>> GetBaixasDaParcelaAsync(int idParcela, CancellationToken ct);

        /// <summary>Titulo rastreado com parcelas.</summary>
        Task<TituloPagar?> GetTituloAsync(int id, CancellationToken ct);
        Task<TituloPagar?> GetTituloByIdSimplesAsync(int id, CancellationToken ct);
        Task<ParcelaPagar?> GetParcelaAsync(int idParcela, CancellationToken ct);
        Task<List<ParcelaPagar>> GetParcelasByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct);
        Task<List<ParcelaPagar>> GetParcelasDoTituloAsync(int idTitulo, CancellationToken ct);
        Task<BaixaPagar?> GetBaixaAsync(int idBaixa, CancellationToken ct);
        /// <summary>Linhas da mesma operacao: mesma parcela e mesmo DataBaixa.</summary>
        Task<List<BaixaPagar>> GetBaixasDaOperacaoAsync(int idParcela, DateTime dataBaixa, CancellationToken ct);
        Task<bool> ExisteEstornoAsync(int idBaixa, CancellationToken ct);
        /// <summary>Algum PAGAMENTO do titulo sem ESTORNO correspondente.</summary>
        Task<bool> TemPagamentoAsync(int idTitulo, CancellationToken ct);
        /// <summary>Algum PAGAMENTO da parcela sem ESTORNO correspondente.</summary>
        Task<bool> ParcelaTemPagamentoAsync(int idParcela, CancellationToken ct);
        Task<bool> FornecedorExisteAsync(int idFornecedor, CancellationToken ct);
        Task<bool> EmpresaExisteAsync(int idEmpresa, CancellationToken ct);
        Task<bool> PlanoContaAtivoAsync(int idPlanoConta, CancellationToken ct);
        Task<bool> PlanoContaExisteAsync(int idPlanoConta, CancellationToken ct);
        Task<bool> TipoPagamentoExisteAsync(int idTipoPagamento, CancellationToken ct);
        Task<bool> ContaBancariaExisteAsync(int idConta, CancellationToken ct);
        Task<Condicoespagamento?> GetCondicaoAsync(int idCondicao, CancellationToken ct);

        Task AddTituloAsync(TituloPagar titulo, CancellationToken ct);
        Task AddBaixasAsync(IEnumerable<BaixaPagar> baixas, CancellationToken ct);
        /// <summary>ChangeTracker.Clear(): chamar no INICIO do delegate transacional (a estrategia de retry pode reexecuta-lo).</summary>
        void ResetTracking();
        Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct);
        /// <summary>Trava (UPDLOCK, ROWLOCK) as linhas de titulo em ordem de id; no-op em provider nao relacional. Chamar dentro da transacao.</summary>
        Task LockTitulosAsync(IEnumerable<int> idsTitulo, CancellationToken ct);
        Task SaveAsync(CancellationToken ct);
    }
}
