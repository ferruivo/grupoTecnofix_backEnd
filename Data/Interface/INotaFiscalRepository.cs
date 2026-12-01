using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.NotaFiscal;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface INotaFiscalRepository
    {
        Task<PagedResult<NotaFiscalListDto>> GetListPagedAsync(
            NotasFiscaisQueryDto query,
            CancellationToken ct = default);

        Task<NotaFiscal?> GetByIdAsync(
            long idNotaFiscal,
            CancellationToken ct = default);

        Task<NotaFiscal?> GetByNumeroAsync(
            long numeroNota,
            int serie,
            string modelo,
            CancellationToken ct = default);

        Task<List<NotaFiscal>> GetAllAsync(
            CancellationToken ct = default);

        Task<NotaFiscal> AddAsync(
            NotaFiscal notaFiscal,
            CancellationToken ct = default);

        Task UpdateAsync(
            NotaFiscal notaFiscal,
            CancellationToken ct = default);

        Task DeleteAsync(
            long idNotaFiscal,
            CancellationToken ct = default);

        Task AddItemAsync(
            NotaFiscalItem item,
            CancellationToken ct = default);

        Task AddTributoItemAsync(
            NotaFiscalItemTributo tributo,
            CancellationToken ct = default);

        Task AddEventoAsync(
            NotaFiscalEvento evento,
            CancellationToken ct = default);

        /// <summary>Marca tributos de item (já rastreados) para exclusão; persiste no próximo SaveAsync.</summary>
        void RemoverTributos(IEnumerable<NotaFiscalItemTributo> tributos);

        /// <summary>Marca itens (já rastreados) para exclusão; persiste no próximo SaveAsync. Remova os tributos antes via RemoverTributos.</summary>
        void RemoverItens(IEnumerable<NotaFiscalItem> itens);

        Task<bool> ExistsAsync(
            long idNotaFiscal,
            CancellationToken ct = default);

        Task<NotaFiscal?> GetByIdForUpdateAsync(long idNotaFiscal, CancellationToken ct = default);

        /// <summary>Lê (sem rastrear) status, protocolo e data de alteração atuais. Null se a nota não existe.</summary>
        Task<(string Status, string? Protocolo, DateTime? DataAlteracao)?> GetEstadoEmissaoAsync(long idNotaFiscal, CancellationToken ct = default);

        /// <summary>Reserva atômica (UPDATE condicional) para emissão: marca EM_PROCESSAMENTO se a nota ainda pode ser emitida. True se reservou.</summary>
        Task<bool> TentarIniciarEmissaoAsync(long idNotaFiscal, DateTime staleAntesDe, CancellationToken ct = default);

        /// <summary>Libera a reserva (EM_PROCESSAMENTO -> statusAnterior), condicional ao status atual ainda ser EM_PROCESSAMENTO.</summary>
        Task LiberarReservaAsync(long idNotaFiscal, string statusAnterior, CancellationToken ct = default);

        Task DeleteAsync(NotaFiscal notaFiscal, CancellationToken ct = default);

        /// <summary>Exclui a nota (com itens/tributos/eventos) e devolve os consumos faturados por ela ao estado Separado, em uma transação. Requer a nota carregada via GetByIdForUpdateAsync.</summary>
        Task DeleteELiberarConsumosAsync(NotaFiscal notaFiscal, CancellationToken ct = default);

        Task SaveAsync(CancellationToken ct = default);
    }
}
