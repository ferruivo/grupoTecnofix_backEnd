using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IClientesLocalidadeService
    {
        Task<ClientesLocalidadeDto> GetAsync(ClientesLocalidadeFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(ClientesLocalidadeFiltroDto filtro, CancellationToken ct);
    }
}
