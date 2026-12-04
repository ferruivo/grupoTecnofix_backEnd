using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IFaturamentoClienteRepository
    {
        Task<List<FaturamentoClienteLinhaDto>> GetLinhasAsync(FaturamentoClienteFiltroDto filtro, int anoInicial, int anoFinal, CancellationToken ct);
    }
}
