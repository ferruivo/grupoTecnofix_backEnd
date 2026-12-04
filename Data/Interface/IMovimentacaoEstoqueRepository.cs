using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IMovimentacaoEstoqueRepository
    {
        /// <summary>skip/take nulos = sem paginacao (export). Retorna linhas (com saldo quando aplicavel) + totais do filtro inteiro.</summary>
        Task<(List<MovimentacaoEstoqueItemDto> Itens, MovimentacaoEstoqueTotaisDto Totais)> GetAsync(MovimentacaoEstoqueFiltroDto filtro, int? skip, int? take, CancellationToken ct);
    }
}
