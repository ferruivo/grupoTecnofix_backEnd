using GrupoTecnofix_Api.Dtos.Estoque;

namespace GrupoTecnofix_Api.Data.Interface
{
    public class EtiquetaSaldoInfo
    {
        public int IdLote { get; set; }
        public int Etq { get; set; }
        public string ProdutoCodigo { get; set; } = "";
        public string ProdutoDescricao { get; set; } = "";
        public int Saldo { get; set; }
    }

    /// <summary>
    /// Separação por etiqueta (expedição). Erros: InvalidOperationException (422), KeyNotFoundException (404).
    /// </summary>
    public interface ISeparacaoRepository
    {
        Task<List<SeparacaoItemDto>> GetItensAsync(int idCliente, CancellationToken ct);
        Task<List<SeparacaoItemDto>> GetRealizadasAsync(int idCliente, CancellationToken ct);
        Task<SeparacaoConfirmarResponseDto> ConfirmarAsync(SeparacaoConfirmarRequestDto dto, string usuario, CancellationToken ct);
        Task<SeparacaoEstornarResponseDto> EstornarAsync(int idConsumolote, CancellationToken ct);
        Task<EtiquetaLiberacaoInfoDto> GetEtiquetaAsync(int idLote, int etq, int? idProduto, CancellationToken ct);
        /// <summary>Etiquetas (lote, etq) com saldo atual; lança KeyNotFoundException se alguma não estiver alocada.</summary>
        Task<List<EtiquetaSaldoInfo>> GetSaldosAsync(IReadOnlyCollection<(int IdLote, int Etq)> refs, CancellationToken ct);
    }
}
