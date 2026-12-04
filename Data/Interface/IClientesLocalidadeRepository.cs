using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IClientesLocalidadeRepository
    {
        Task<List<ClientesLocalidadeItemDto>> GetClientesAsync(ClientesLocalidadeFiltroDto f, CancellationToken ct);
    }
}
