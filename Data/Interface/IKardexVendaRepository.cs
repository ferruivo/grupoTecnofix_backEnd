using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IKardexVendaRepository
    {
        /// <summary>skip/take nulos = sem paginacao (export). Retorna linhas + total + soma de quantidade/valor do filtro inteiro.</summary>
        Task<(List<KardexVendaItemDto> Itens, KardexVendaTotaisDto Totais)> GetAsync(KardexVendaFiltroDto filtro, int? skip, int? take, CancellationToken ct);
    }
}
