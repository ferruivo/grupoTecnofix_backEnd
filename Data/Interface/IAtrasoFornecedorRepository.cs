using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IAtrasoFornecedorRepository
    {
        Task<List<AtrasoFornecedorEntregaBrutaDto>> GetEntregasAsync(DateOnly ini, DateOnly fim, int? idFornecedor, CancellationToken ct);
        Task<string?> GetNomeFornecedorAsync(int idFornecedor, CancellationToken ct);
    }
}
