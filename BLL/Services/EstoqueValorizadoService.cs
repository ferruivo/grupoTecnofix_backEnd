using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class EstoqueValorizadoService : IEstoqueValorizadoService
    {
        private readonly IEstoqueValorizadoRepository _repo;

        public EstoqueValorizadoService(IEstoqueValorizadoRepository repo) => _repo = repo;

        private static string GrupoDe(string codigo) => codigo.Length >= 6 ? codigo.Substring(3, 3) : "";

        public async Task<EstoqueValorizadoDto> GetValorizadoAsync(EstoqueValorizadoFiltroDto filtro, CancellationToken ct)
        {
            var lotes = await _repo.GetLotesComSaldoAsync(filtro.Grupo, filtro.IdProduto, ct);

            var itens = lotes.GroupBy(l => new { l.IdProduto, l.Codigo, l.Descricao })
                .Select(g =>
                {
                    var com = g.Where(l => l.CustoUnitario.HasValue).ToList();
                    var saldoCom = com.Sum(l => l.Saldo);
                    var valor = Math.Round(com.Sum(l => l.Saldo * l.CustoUnitario!.Value), 2);
                    return new EstoqueValorizadoItemDto
                    {
                        IdProduto = g.Key.IdProduto,
                        Codigo = g.Key.Codigo,
                        Descricao = g.Key.Descricao,
                        Grupo = GrupoDe(g.Key.Codigo),
                        QtdLotes = g.Count(),
                        Saldo = g.Sum(l => l.Saldo),
                        SaldoComCusto = saldoCom,
                        CustoMedio = saldoCom == 0 ? 0 : Math.Round(valor / saldoCom, 4),
                        Valor = valor,
                        SaldoSemCusto = g.Where(l => !l.CustoUnitario.HasValue).Sum(l => l.Saldo)
                    };
                })
                .OrderBy(x => x.Codigo).ToList();

            var sem = lotes.Where(l => !l.CustoUnitario.HasValue).Select(l => new EstoqueValorizadoSemCustoLoteDto
            {
                IdLote = l.IdLote, IdProduto = l.IdProduto, Codigo = l.Codigo, Descricao = l.Descricao,
                PedidoCompra = l.PedidoCompra, ItemPedidoCompra = l.ItemPedidoCompra, Saldo = l.Saldo
            }).ToList();

            return new EstoqueValorizadoDto
            {
                Itens = itens,
                Totais = new EstoqueValorizadoTotaisDto
                {
                    QtdProdutos = itens.Count,
                    QtdLotes = lotes.Count,
                    Saldo = itens.Sum(x => x.Saldo),
                    SaldoComCusto = itens.Sum(x => x.SaldoComCusto),
                    Valor = itens.Sum(x => x.Valor)
                },
                SemCusto = new EstoqueValorizadoSemCustoDto { QtdLotes = sem.Count, Saldo = sem.Sum(x => x.Saldo), Itens = sem }
            };
        }

        public async Task<byte[]> ExportValorizadoAsync(EstoqueValorizadoFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetValorizadoAsync(filtro, ct);
            var colunas = new List<Coluna<EstoqueValorizadoItemDto>>
            {
                Coluna<EstoqueValorizadoItemDto>.Texto("Código", x => x.Codigo),
                Coluna<EstoqueValorizadoItemDto>.Texto("Descrição", x => x.Descricao),
                Coluna<EstoqueValorizadoItemDto>.Inteiro("Lotes", x => x.QtdLotes),
                Coluna<EstoqueValorizadoItemDto>.Decimal("Saldo", x => x.Saldo),
                Coluna<EstoqueValorizadoItemDto>.Decimal("Saldo c/ custo", x => x.SaldoComCusto),
                Coluna<EstoqueValorizadoItemDto>.Decimal("Custo médio", x => x.CustoMedio),
                Coluna<EstoqueValorizadoItemDto>.Decimal("Valor", x => x.Valor),
                Coluna<EstoqueValorizadoItemDto>.Decimal("Saldo sem custo", x => x.SaldoSemCusto)
            };
            var t = r.Totais;
            var totais = new object?[] { "Total Geral", "", t.QtdLotes, t.Saldo, t.SaldoComCusto, "", t.Valor, r.SemCusto.Saldo };
            return RelatorioExcel.Gerar("Estoque Valorizado", colunas, r.Itens, totais);
        }

        public async Task<LotesPorGrupoDto> GetLotesPorGrupoAsync(string? grupo, CancellationToken ct)
        {
            var lotes = await _repo.GetLotesComSaldoAsync(grupo, null, ct);
            var itens = lotes.Select(l => new LoteGrupoItemDto
            {
                Grupo = GrupoDe(l.Codigo), Codigo = l.Codigo, Descricao = l.Descricao, IdLote = l.IdLote,
                Status = l.Status, DataEntrada = l.DataEntrada, PedidoCompra = l.PedidoCompra, Saldo = l.Saldo
            }).OrderBy(x => x.Grupo).ThenBy(x => x.Codigo).ThenBy(x => x.IdLote).ToList();
            return new LotesPorGrupoDto { Itens = itens, QtdLotes = itens.Count, SaldoTotal = itens.Sum(x => x.Saldo) };
        }

        public async Task<byte[]> ExportLotesPorGrupoAsync(string? grupo, CancellationToken ct)
        {
            var r = await GetLotesPorGrupoAsync(grupo, ct);
            var colunas = new List<Coluna<LoteGrupoItemDto>>
            {
                Coluna<LoteGrupoItemDto>.Texto("Grupo", x => x.Grupo),
                Coluna<LoteGrupoItemDto>.Texto("Código", x => x.Codigo),
                Coluna<LoteGrupoItemDto>.Texto("Descrição", x => x.Descricao),
                Coluna<LoteGrupoItemDto>.Inteiro("Lote", x => x.IdLote),
                Coluna<LoteGrupoItemDto>.Texto("Status", x => x.Status),
                Coluna<LoteGrupoItemDto>.Data("Entrada", x => x.DataEntrada),
                Coluna<LoteGrupoItemDto>.Inteiro("Pedido compra", x => x.PedidoCompra),
                Coluna<LoteGrupoItemDto>.Decimal("Saldo", x => x.Saldo)
            };
            var totais = new object?[] { "Total Geral", "", "", r.QtdLotes, "", "", "", r.SaldoTotal };
            return RelatorioExcel.Gerar("Lotes por Grupo", colunas, r.Itens, totais);
        }
    }
}
