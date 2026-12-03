using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Financeiro;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    /// <summary>Lancada quando o banco rejeita chave unica (idempotencia da parcela / pendencia aberta).</summary>
    public class RegistroDuplicadoException : Exception
    {
        public RegistroDuplicadoException(Exception? inner = null) : base("Registro duplicado.", inner) { }
    }

    public interface IReceberGeradorRepository
    {
        Task<NotaFiscal?> GetNotaAsync(long idNotaFiscal, CancellationToken ct);
        Task<Cfop?> GetCfopAsync(int idCfop, CancellationToken ct);
        Task<Condicoespagamento?> GetCondicaoAsync(int idCondicao, CancellationToken ct);
        Task<bool> ClienteExisteAsync(int idCliente, CancellationToken ct);
        Task<int?> GetDiaSemanaClienteAsync(int idCliente, CancellationToken ct);
        /// <summary>Mesma empresa que NotaFiscalService usa (primeira por razao social).</summary>
        Task<int?> GetEmpresaPrincipalIdAsync(CancellationToken ct);
        Task<bool> ExisteParcelaDaNotaAsync(long idNotaFiscal, CancellationToken ct);
        Task<int?> GetIdTituloDaNotaAsync(long idNotaFiscal, CancellationToken ct);
        Task<List<TituloReceber>> GetTitulosDaNotaAsync(long idNotaFiscal, CancellationToken ct);
        Task AddTituloAsync(TituloReceber titulo, CancellationToken ct);

        Task<PendenciaFinanceira?> GetPendenciaAbertaAsync(long idNotaFiscal, string tipo, CancellationToken ct);
        Task AddPendenciaAsync(PendenciaFinanceira p, CancellationToken ct);
        Task<PagedResult<PendenciaFinanceiraListDto>> GetPendenciasPagedAsync(int page, int pageSize, string? tipo, bool? resolvida, CancellationToken ct);

        /// <summary>ChangeTracker.Clear(): chamar no INICIO do delegate transacional (a estrategia de retry pode reexecuta-lo).</summary>
        void ResetTracking();
        Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct);
        /// <exception cref="RegistroDuplicadoException">violacao de indice unico</exception>
        Task SaveAsync(CancellationToken ct);
        /// <summary>Descarta do ChangeTracker entidades financeiras pendentes (apos falha de gravacao).</summary>
        void DescartarPendentes();
    }
}
