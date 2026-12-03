using GrupoTecnofix_Api.Dtos.Financeiro;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IFluxoFinanceiroRepository
    {
        /// <summary>Agregacao no banco: por data (De..Ate) e bloco em atraso (&lt; De), por lado.</summary>
        Task<FluxoAgregado> GetFluxoAsync(FluxoFiltro f, CancellationToken ct);

        Task<List<ResumoTituloLinhaDto>> GetResumoAsync(bool receber, ResumoTitulosFiltro f, int take, CancellationToken ct);
    }
}
