using GrupoTecnofix_Api.Dtos.Estoque;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface ISeparacaoService
    {
        Task<SeparacaoItensResponseDto> GetItensAsync(int idCliente, CancellationToken ct);
        Task<SeparacaoItensResponseDto> GetRealizadasAsync(int idCliente, CancellationToken ct);
        Task<EtiquetaLiberacaoInfoDto> GetEtiquetaAsync(int idLote, int etq, int? idProduto, CancellationToken ct);
        Task<SeparacaoConfirmarResponseDto> ConfirmarAsync(SeparacaoConfirmarRequestDto dto, CancellationToken ct);
        Task<SeparacaoEstornarResponseDto> EstornarAsync(SeparacaoEstornarRequestDto dto, CancellationToken ct);
        /// <returns>PDF no saldo atual das etiquetas, ou null se nenhuma tiver saldo.</returns>
        Task<byte[]?> GerarPdfEtiquetasAsync(IReadOnlyCollection<EtiquetaRefDto>? etiquetas, CancellationToken ct);
    }
}
