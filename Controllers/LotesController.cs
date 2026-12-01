using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Dtos.Especificacao;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Authorize]
    public class LotesController : ControllerBase
    {
        private readonly AppDbContext _db;

        public LotesController(AppDbContext db) => _db = db;

        // GET /lotes/{idLote} - cabecalho do lote (somente leitura), inclusive concluidos.
        [Authorize(Policy = "inspecaolote.read")]
        [HttpGet("/lotes/{idLote:int}")]
        public async Task<IActionResult> GetResumo([FromRoute] int idLote, CancellationToken ct = default)
        {
            if (idLote <= 0)
                return UnprocessableEntity(new { message = "Lote inválido." });

            var row = await _db.Lotes
                .AsNoTracking()
                .Where(l => l.IdLote == idLote)
                .Select(l => new
                {
                    l.IdLote,
                    l.IdProduto,
                    ProdutoCodigo = _db.Produtos.Where(p => p.IdProduto == l.IdProduto).Select(p => p.Codigo).FirstOrDefault(),
                    ProdutoDescricao = _db.Produtos.Where(p => p.IdProduto == l.IdProduto).Select(p => p.Descricao).FirstOrDefault(),
                    l.PedidoCompra,
                    l.DataEntrada,
                    l.NfCompra,
                    l.Certificado,
                    l.Quantidade,
                    l.Status
                })
                .FirstOrDefaultAsync(ct);

            if (row == null)
                return NotFound(new { message = "Lote não encontrado." });

            var status = (row.Status ?? string.Empty).Trim();
            // Mesma regra de LotesInspecoesController.ValidarLoteEditavelAsync: editavel somente se 'I'.
            var aguardando = string.Equals(status, "I", StringComparison.OrdinalIgnoreCase);

            var dto = new LoteResumoDto
            {
                IdLote = row.IdLote,
                IdProduto = row.IdProduto,
                ProdutoCodigo = row.ProdutoCodigo,
                ProdutoDescricao = row.ProdutoDescricao,
                IdPedidoCompra = row.PedidoCompra,
                Data = row.DataEntrada,
                Nf = row.NfCompra == 0 ? null : row.NfCompra.ToString(),
                Certificado = row.Certificado,
                QuantidadeRecebida = row.Quantidade,
                Status = status,
                Situacao = status.ToUpperInvariant() switch
                {
                    "I" => "Aguardando inspeção",
                    "A" => "Aprovado",
                    "R" => "Reprovado",
                    "C" => "Condicional",
                    _ => status
                },
                InspecaoConcluida = !aguardando,
                Editavel = aguardando
            };

            return Ok(dto);
        }
    }
}
