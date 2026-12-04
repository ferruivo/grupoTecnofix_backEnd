using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IFaturamentoFornecedorRepository
    {
        Task<List<FaturamentoFornecedorLinhaDto>> GetLinhasAsync(FaturamentoFornecedorFiltroDto filtro, CancellationToken ct);
        Task<Dictionary<int, string>> GetNomesFornecedoresAsync(IEnumerable<int> ids, CancellationToken ct);
    }
}
