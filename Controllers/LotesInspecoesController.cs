using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Especificacao;
using GrupoTecnofix_Api.Dtos.Estoque;
using GrupoTecnofix_Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Route("lotes/{idLote:int}/inspecoes")]
    [Authorize]
    public class LotesInspecoesController : ControllerBase
    {
        private readonly ILotesInspecoesService _service;
        private readonly AppDbContext _db;

        public LotesInspecoesController(ILotesInspecoesService service, AppDbContext db)
        {
            _service = service;
            _db = db;
        }

        [Authorize(Policy = "inspecaolote.read")]
        [HttpGet]
        public async Task<IActionResult> Get([FromRoute] int idLote, CancellationToken ct = default)
            => Ok(await _service.GetByLoteAsync(idLote, ct));

        [Authorize(Policy = "inspecaolote.read")]
        [HttpGet("{idEspecificacao:int}")]
        public async Task<IActionResult> GetByEspecificacao([FromRoute] int idLote, [FromRoute] int idEspecificacao, CancellationToken ct = default)
            => Ok(await _service.GetByLoteEspecificacaoAsync(idLote, idEspecificacao, ct));

        [Authorize(Policy = "inspecaolote.update")]
        [HttpPost]
        public async Task<IActionResult> CreateOrUpdateBatch([FromRoute] int idLote, [FromBody] LoteInspecaoBatchDto dto, CancellationToken ct = default)
        {
            // Regra: so lote aguardando inspecao ('I') pode ser alterado. Checado antes de gravar qualquer coisa.
            var bloqueio = await ValidarLoteEditavelAsync(idLote, ct);
            if (bloqueio != null) return bloqueio;

            // Ensure every item uses the route lote id
            foreach (var it in dto.Items)
                it.IdLote = idLote;

            // create or update all inspecoes
            try
            {
                await _service.CreateOrUpdateBatchAsync(idLote, dto.Items, dto.StatusLote, ct);
            }
            catch (InvalidOperationException ex)
            {
                return UnprocessableEntity(new { message = ex.Message });
            }

            // If a lote status was provided, update the lote status (conclusao da inspecao)
            if (!string.IsNullOrWhiteSpace(dto.StatusLote))
            {
                var lote = await _db.Lotes.FirstOrDefaultAsync(l => l.IdLote == idLote, ct);
                if (lote == null)
                    return NotFound(new { message = "Lote não encontrado." });

                lote.Status = dto.StatusLote;
                await _db.SaveChangesAsync(ct);
            }

            return NoContent();
        }

        [Authorize(Policy = "inspecaolote.update")]
        [HttpDelete("{idLoteInspecao:int}")]
        public async Task<IActionResult> Delete([FromRoute] int idLote, [FromRoute] int idLoteInspecao, CancellationToken ct = default)
        {
            // 404 se o lote nao existe; 404 se a inspecao nao pertence a este lote (o dono e o lote da rota); depois 422 se concluido.
            var existeLote = await _db.Lotes.AsNoTracking().AnyAsync(l => l.IdLote == idLote, ct);
            if (!existeLote)
                return NotFound(new { message = "Lote não encontrado." });

            var pertence = await _db.Set<GrupoTecnofix_Api.Models.LoteInspecao>().AsNoTracking()
                .AnyAsync(x => x.IdLoteInspecao == idLoteInspecao && x.IdLote == idLote, ct);
            if (!pertence)
                return NotFound(new { message = "Inspeção não encontrada para este lote." });

            var bloqueio = await ValidarLoteEditavelAsync(idLote, ct);
            if (bloqueio != null) return bloqueio;

            await _service.DeleteAsync(idLoteInspecao, ct);
            return NoContent();
        }

        // Retorna null se o lote existe e esta aguardando inspecao ('I'); senao 404/422.
        private async Task<IActionResult?> ValidarLoteEditavelAsync(int idLote, CancellationToken ct)
        {
            var status = await _db.Lotes.AsNoTracking()
                .Where(l => l.IdLote == idLote)
                .Select(l => new { l.Status })
                .FirstOrDefaultAsync(ct);

            if (status == null)
                return NotFound(new { message = "Lote não encontrado." });

            if (!string.Equals(status.Status?.Trim(), "I", StringComparison.OrdinalIgnoreCase))
                return UnprocessableEntity(new { message = "Este lote já teve a inspeção concluída e não pode mais ser alterado." });

            return null;
        }
        // GET /lotes/pendentes - retorna todos os lotes com status 'I'
        [Authorize(Policy = "inspecaolote.read")]
        [HttpGet("/lotes/pendentes")]
        public async Task<IActionResult> GetLotesPendentes(CancellationToken ct = default)
        {
            var items = await _db.Lotes
                .AsNoTracking()
                .Where(l => l.Status == "I")
                .OrderBy(l => l.IdLote)
                .Select(l => new RecebimentoLoteDto
                {
                    Id = l.IdLote,
                    IdLote = l.IdLote,

                    IdPedidoCompra = l.PedidoCompra,
                    IdPedidoCompraItem = l.ItemPedidoCompra,

                    Item = l.ItemPedidoCompra,
                    
                    IdProduto = l.IdProduto,
                    ProdutoCodigo = _db.Produtos
                        .Where(p => p.IdProduto == l.IdProduto)
                        .Select(p => p.Codigo)
                        .FirstOrDefault(),

                    ProdutoDescricao = _db.Produtos
                        .Where(p => p.IdProduto == l.IdProduto)
                        .Select(p => p.Descricao)
                        .FirstOrDefault(),

                    Data = l.DataEntrada,

                    Nf = l.NfCompra == 0 ? null : l.NfCompra.ToString(),
                    Certificado = l.Certificado,

                    QuantidadeRecebida = l.Quantidade,
                    Status = l.Status,
                    Observacao = l.Obs
                })
                .ToListAsync(ct);

            return Ok(items);
        }
    }
}
