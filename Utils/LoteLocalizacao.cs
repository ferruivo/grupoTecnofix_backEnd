using GrupoTecnofix_Api.Data;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Utils
{
    public static class LoteLocalizacao
    {
        /// <summary>Por lote: prateleiras distintas das etiquetas com Qtd > 0 (ex.: "A1, A2"). Lote sem etiqueta ativa fica fora do mapa.</summary>
        public static async Task<Dictionary<int, string>> GetAsync(AppDbContext db, IReadOnlyCollection<int> loteIds, CancellationToken ct)
        {
            if (loteIds.Count == 0) return new();

            var ids = loteIds.Distinct().ToList();
            var rows = await db.AlocacaoMaterials.AsNoTracking()
                .Where(a => ids.Contains(a.IdLote) && a.Qtd > 0)
                .Select(a => new { a.IdLote, a.IdPrateleira })
                .ToListAsync(ct);
            if (rows.Count == 0) return new();

            var pratIds = rows.Select(r => int.TryParse(r.IdPrateleira, out var v) ? (int?)v : null)
                .Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToList();
            var prats = pratIds.Count == 0
                ? new Dictionary<int, string>()
                : await db.Prateleiras.AsNoTracking()
                    .Where(p => p.IdPrateleira != null && pratIds.Contains(p.IdPrateleira.Value))
                    .ToDictionaryAsync(p => p.IdPrateleira!.Value, p => p.Descricao, ct);

            return rows
                .GroupBy(r => r.IdLote)
                .ToDictionary(
                    g => g.Key,
                    g => string.Join(", ", g
                        .Select(r => int.TryParse(r.IdPrateleira, out var v) && prats.TryGetValue(v, out var d) ? d : null)
                        .Where(d => !string.IsNullOrWhiteSpace(d))
                        .Distinct()
                        .OrderBy(d => d, StringComparer.OrdinalIgnoreCase)));
        }
    }
}
