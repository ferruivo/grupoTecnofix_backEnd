using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IFaturamentoClienteService
    {
        Task<FaturamentoClienteDto> GetAsync(FaturamentoClienteFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(FaturamentoClienteFiltroDto filtro, CancellationToken ct);
    }
}
