using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface ICertificadoQualidadeRepository
    {
        /// <summary>Null quando a NF nao existe.</summary>
        Task<CertificadoBrutoDto?> GetAsync(CertificadoQualidadeFiltroDto filtro, CancellationToken ct);
    }
}
