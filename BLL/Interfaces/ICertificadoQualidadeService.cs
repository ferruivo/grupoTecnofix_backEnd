using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface ICertificadoQualidadeService
    {
        Task<CertificadoQualidadeDto> GetAsync(CertificadoQualidadeFiltroDto filtro, CancellationToken ct);
        Task<byte[]> GetPdfAsync(CertificadoQualidadeFiltroDto filtro, CancellationToken ct);
    }
}
