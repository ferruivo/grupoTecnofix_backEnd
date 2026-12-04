using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IIqfRepository
    {
        Task<List<IqfContagemDto>> GetContagensAsync(int ano, int mesIni, int mesFim, int? idFornecedor, CancellationToken ct);
        Task<string?> GetNomeFornecedorAsync(int idFornecedor, CancellationToken ct);
    }
}
