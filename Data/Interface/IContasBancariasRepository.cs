using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.ContaBancaria;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IContasBancariasRepository
    {
        Task<PagedResult<ContaBancariaListDto>> GetListPagedAsync(int page, int pageSize, string? search, CancellationToken ct);
        Task<List<ContaBancariaListDto>> GetListAsync(string? search, CancellationToken ct);
        Task<List<ContaBancariaExcelDto>> GetListExcelAsync(string? search, CancellationToken ct);
        Task<ContaBancarium?> GetByIdAsync(int id, CancellationToken ct);
        Task<ContaBancarium?> GetPadraoAsync(int idEmpresa, CancellationToken ct);
        Task AddAsync(ContaBancarium conta, CancellationToken ct);
        /// <summary>Desmarca Padrao das contas da empresa (exceto exceptId) e salva imediatamente.</summary>
        Task ClearPadraoAsync(int idEmpresa, int? exceptId, CancellationToken ct);
        /// <summary>Executa a acao em transacao quando o provider suporta (relacional).</summary>
        /// <summary>ChangeTracker.Clear(): chamar no INICIO do delegate transacional (a estrategia de retry pode reexecuta-lo).</summary>
        void ResetTracking();
        Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct);
        Task<bool> EmpresaExisteAsync(int idEmpresa, CancellationToken ct);
        Task SaveAsync(CancellationToken ct);
    }
}
