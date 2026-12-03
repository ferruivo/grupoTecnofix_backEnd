using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Retorno;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IRetornosRepository
    {
        Task<PagedResult<RetornoListDto>> GetListPagedAsync(int page, int pageSize, int? idConta, DateOnly? de, DateOnly? ate, CancellationToken ct);
        Task<RetornoDetalheDto?> GetDetalheAsync(int id, CancellationToken ct);
        Task<ContaBancarium?> GetContaAsync(int idConta, CancellationToken ct);
        Task<bool> HashExisteAsync(int idConta, string hash, CancellationToken ct);
        /// <summary>Ids dos titulos das parcelas da conta com esses nossos numeros (sem tracking), para travar antes de ler as parcelas.</summary>
        Task<List<int>> GetTituloIdsPorNossoNumeroAsync(int idConta, IReadOnlyCollection<string> nossos, CancellationToken ct);
        /// <summary>Trava (UPDLOCK, ROWLOCK) os titulos em ordem de id; no-op em provider nao relacional.</summary>
        Task LockTitulosAsync(IEnumerable<int> idsTitulo, CancellationToken ct);
        Task<List<ParcelaReceber>> GetParcelasPorNossoNumeroAsync(int idConta, IReadOnlyCollection<string> nossos, CancellationToken ct);
        Task AddRetornoAsync(Retorno retorno, CancellationToken ct);
        /// <summary>ChangeTracker.Clear(): chamar no INICIO do delegate transacional (a estrategia de retry pode reexecuta-lo).</summary>
        void ResetTracking();
        Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct);
        Task SaveAsync(CancellationToken ct);
    }
}
