using GrupoTecnofix_Api.Dtos.Tributacao;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface ITributacaoService
    {
        Task<TributacaoParametrosDto> GetParametrosAsync(CancellationToken ct);
        Task UpdateExcecoesProdutoAsync(List<ExcecaoProdutoDto> itens, CancellationToken ct);
        Task<List<TributacaoMvaDto>> ListMvaAsync(string? uf, CancellationToken ct);
        Task UpdateMvaAsync(List<TributacaoMvaDto> itens, CancellationToken ct);
        Task<List<TributacaoDifalUfDto>> ListDifalUfAsync(CancellationToken ct);
        Task UpdateDifalUfAsync(List<TributacaoDifalUfDto> itens, CancellationToken ct);
        Task<List<TributacaoIbsCbsAliquotaDto>> ListIbsCbsAliquotasAsync(CancellationToken ct);
        Task UpdateIbsCbsAliquotasAsync(List<TributacaoIbsCbsAliquotaDto> itens, CancellationToken ct);
        Task<List<TributacaoSimplesAliquotaDto>> ListSimplesAliquotasAsync(int? ano, CancellationToken ct);
        Task UpdateSimplesAliquotasAsync(List<TributacaoSimplesAliquotaDto> itens, CancellationToken ct);
        Task<TributacaoClientesStDto> GetClientesStAsync(CancellationToken ct);
        Task UpdateClientesStAsync(TributacaoClientesStDto dto, CancellationToken ct);
    }
}
