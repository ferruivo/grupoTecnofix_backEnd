using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Retorno;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IRetornosService
    {
        Task<PagedResult<RetornoListDto>> GetPagedAsync(int page, int pageSize, int? idConta, DateOnly? de, DateOnly? ate, CancellationToken ct);
        Task<RetornoDetalheDto> GetByIdAsync(int id, CancellationToken ct);
        Task<RetornoDetalheDto> ProcessarAsync(int idContaBancaria, string nomeArquivo, Stream conteudo, CancellationToken ct = default);
    }
}
