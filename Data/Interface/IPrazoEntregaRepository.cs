using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IPrazoEntregaRepository
    {
        Task<List<PrazoEntregaItemBrutoDto>> GetItensAsync(DateOnly ini, DateOnly fim, int? idCliente, CancellationToken ct);
        Task<string?> GetNomeClienteAsync(int idCliente, CancellationToken ct);
    }
}
