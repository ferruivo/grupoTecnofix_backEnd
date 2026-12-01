using GrupoTecnofix_Api.Data;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Utils
{
    /// <summary>
    /// Restrição de fornecedores do cliente (tabela CLIENTE_FORNECEDOR): Tipo 1 = whitelist, 2 = blacklist.
    /// Whitelist presente => só fornecedores listados (lote sem fornecedor é recusado, como o INNER JOIN do Delphi).
    /// Blacklist => fornecedores listados são recusados.
    /// </summary>
    public sealed class RestricaoFornecedorCliente
    {
        public const byte TipoWhitelist = 1;
        public const byte TipoBlacklist = 2;

        private readonly HashSet<int> _white;
        private readonly HashSet<int> _black;

        private RestricaoFornecedorCliente(HashSet<int> white, HashSet<int> black)
        {
            _white = white;
            _black = black;
        }

        public bool TemRestricao => _white.Count > 0 || _black.Count > 0;

        public static async Task<RestricaoFornecedorCliente> CarregarAsync(AppDbContext db, int idCliente, CancellationToken ct)
        {
            var rows = await db.ClienteFornecedors.AsNoTracking()
                .Where(x => x.IdCliente == idCliente)
                .Select(x => new { x.IdFornecedor, x.Tipo })
                .ToListAsync(ct);
            return new RestricaoFornecedorCliente(
                rows.Where(r => r.Tipo == TipoWhitelist).Select(r => r.IdFornecedor).ToHashSet(),
                rows.Where(r => r.Tipo == TipoBlacklist).Select(r => r.IdFornecedor).ToHashSet());
        }

        public bool Permite(int? idFornecedor)
        {
            if (_white.Count > 0 && (idFornecedor is null || !_white.Contains(idFornecedor.Value))) return false;
            if (idFornecedor is not null && _black.Contains(idFornecedor.Value)) return false;
            return true;
        }
    }
}
