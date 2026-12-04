using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IMovimentacaoEstoqueService
    {
        Task<MovimentacaoEstoqueDto> GetAsync(MovimentacaoEstoqueFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(MovimentacaoEstoqueFiltroDto filtro, CancellationToken ct);
    }
}
