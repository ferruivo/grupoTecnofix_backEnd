using GrupoTecnofix_Api.Dtos.Tributacao;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface ITributacaoRepository
    {
        // Leitura para o motor (AsNoTracking)
        Task<EmpresaTributacaoInfo?> GetEmpresaAsync(CancellationToken ct);
        Task<List<TributacaoExcecaoProduto>> ListExcecoesAtivasAsync(CancellationToken ct);
        Task<List<TributacaoMva>> ListMvaAtivasAsync(string? uf, CancellationToken ct);
        Task<List<ProdutoTributacaoInfo>> GetProdutosAsync(IEnumerable<int> ids, CancellationToken ct);
        Task<DestinatarioTributacaoInfo?> GetDestinatarioAsync(string? tipo, int? id, CancellationToken ct);
        Task<List<TributacaoDifalUf>> ListDifalUfAtivasAsync(string? uf, CancellationToken ct);
        Task<TributacaoIbsCbsAliquota?> GetIbsCbsAliquotaAsync(int ano, CancellationToken ct);
        Task<List<TributacaoIbsCbsAliquota>> ListIbsCbsAliquotasAsync(CancellationToken ct);
        Task<List<TributacaoIbsCbsAliquota>> ListIbsCbsAliquotasForUpdateAsync(CancellationToken ct);
        Task<TributacaoSimplesAliquota?> GetSimplesAliquotaAsync(int ano, int mes, CancellationToken ct);
        Task<List<TributacaoSimplesAliquota>> ListSimplesAliquotasAsync(int? ano, CancellationToken ct);

        // Escrita (entidades rastreadas)
        Task<List<TributacaoExcecaoProduto>> ListExcecoesForUpdateAsync(CancellationToken ct);
        Task<List<TributacaoMva>> ListMvaForUpdateAsync(CancellationToken ct);
        Task<List<TributacaoClienteSt>> ListClientesStForUpdateAsync(CancellationToken ct);
        Task<List<TributacaoDifalUf>> ListDifalUfForUpdateAsync(CancellationToken ct);
        Task<List<TributacaoSimplesAliquota>> ListSimplesAliquotasForUpdateAsync(CancellationToken ct);
        Task<List<ClienteStInfo>> ListClientesStAtivosAsync(CancellationToken ct);
        void Add<T>(T entity) where T : class;
        Task SaveAsync(CancellationToken ct);
    }
}
