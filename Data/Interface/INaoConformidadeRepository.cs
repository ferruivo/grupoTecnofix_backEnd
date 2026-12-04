using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.NaoConformidade;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface INaoConformidadeRepository
    {
        Task<PagedResult<NaoConformidadeListDto>> GetListPagedAsync(int page, int pageSize, NaoConformidadeFiltro filtro, CancellationToken ct);
        Task<List<NaoConformidadeExcelDto>> GetListExcelAsync(NaoConformidadeFiltro filtro, CancellationToken ct);
        Task<NaoConformidadeDto?> GetDetalheAsync(int id, CancellationToken ct);
        /// <summary>Entidade rastreada, com Acoes (para update/delete).</summary>
        Task<NaoConformidade?> GetByIdAsync(int id, CancellationToken ct);
        Task<bool> LoteExisteAsync(int idLote, CancellationToken ct);
        Task<bool> DestinatarioExisteAsync(string tipo, int id, CancellationToken ct);
        Task AddAsync(NaoConformidade nc, CancellationToken ct);
        void Remove(NaoConformidade nc);
        void RemoveAcao(NaoConformidadeAcao acao);
        Task SaveAsync(CancellationToken ct);
    }
}
