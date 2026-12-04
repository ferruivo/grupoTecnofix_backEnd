using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class SaldoEstoqueService : ISaldoEstoqueService
    {
        private readonly ISaldoEstoqueRepository _repo;

        public SaldoEstoqueService(ISaldoEstoqueRepository repo) => _repo = repo;

        public async Task<SaldoEstoqueDto> GetSaldoAsync(SaldoEstoqueFiltroDto filtro, CancellationToken ct)
        {
            var itens = await _repo.GetSaldoAsync(filtro, ct);
            return new SaldoEstoqueDto
            {
                Itens = itens,
                Totais = new SaldoEstoqueTotaisDto
                {
                    QtdProdutos = itens.Count,
                    Disponivel = itens.Sum(i => i.Disponivel),
                    EmInspecao = itens.Sum(i => i.EmInspecao),
                    Reservado = itens.Sum(i => i.Reservado),
                    AReceber = itens.Sum(i => i.AReceber),
                    ProdutosAbaixoMinimo = itens.Count(i => i.Minimo.HasValue && i.Minimo > 0 && i.Disponivel < i.Minimo),
                    ProdutosSemEstoque = itens.Count(i => i.SaldoLivre < 0)
                }
            };
        }

        public async Task<byte[]> ExportSaldoAsync(SaldoEstoqueFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetSaldoAsync(filtro, ct);
            var t = r.Totais;
            var colunas = new List<Coluna<SaldoEstoqueItemDto>>
            {
                Coluna<SaldoEstoqueItemDto>.Texto("Código", x => x.Codigo),
                Coluna<SaldoEstoqueItemDto>.Texto("Descrição", x => x.Descricao),
                Coluna<SaldoEstoqueItemDto>.Texto("Un.", x => x.Unidade),
                Coluna<SaldoEstoqueItemDto>.Texto("Grupo", x => x.Grupo),
                Coluna<SaldoEstoqueItemDto>.Inteiro("Mínimo", x => x.Minimo),
                Coluna<SaldoEstoqueItemDto>.Decimal("Disponível", x => x.Disponivel),
                Coluna<SaldoEstoqueItemDto>.Decimal("Em inspeção", x => x.EmInspecao),
                Coluna<SaldoEstoqueItemDto>.Decimal("Reservado (pedidos)", x => x.Reservado),
                Coluna<SaldoEstoqueItemDto>.Decimal("Saldo livre", x => x.SaldoLivre),
                Coluna<SaldoEstoqueItemDto>.Decimal("A receber", x => x.AReceber)
            };
            var totais = new object?[] { "TOTAL", t.QtdProdutos, null, null, null, t.Disponivel, t.EmInspecao, t.Reservado, t.Disponivel - t.Reservado, t.AReceber };
            return RelatorioExcel.Gerar("Saldo de estoque", colunas, r.Itens, totais);
        }

        public async Task<ConsultaLoteDto> GetLotesAsync(ConsultaLoteFiltroDto filtro, CancellationToken ct)
        {
            if (filtro.DataInicio.HasValue && filtro.DataFim.HasValue && filtro.DataInicio.Value.Date > filtro.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");
            var itens = await _repo.GetLotesAsync(filtro, ct);
            return new ConsultaLoteDto
            {
                Itens = itens,
                Totais = new ConsultaLoteTotaisDto
                {
                    QtdLotes = itens.Count,
                    Quantidade = itens.Sum(i => i.Quantidade),
                    Utilizada = itens.Sum(i => i.Utilizada),
                    Saldo = itens.Sum(i => i.Saldo)
                }
            };
        }

        public async Task<byte[]> ExportLotesAsync(ConsultaLoteFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetLotesAsync(filtro, ct);
            var t = r.Totais;
            var colunas = new List<Coluna<ConsultaLoteItemDto>>
            {
                Coluna<ConsultaLoteItemDto>.Inteiro("Lote", x => x.IdLote),
                Coluna<ConsultaLoteItemDto>.Data("Entrada", x => x.DataEntrada),
                Coluna<ConsultaLoteItemDto>.Texto("Código", x => x.Codigo),
                Coluna<ConsultaLoteItemDto>.Texto("Descrição", x => x.Descricao),
                Coluna<ConsultaLoteItemDto>.Texto("Fornecedor", x => x.Fornecedor),
                Coluna<ConsultaLoteItemDto>.Inteiro("Pedido compra", x => x.PedidoCompra),
                Coluna<ConsultaLoteItemDto>.Inteiro("NF compra", x => x.NfCompra),
                Coluna<ConsultaLoteItemDto>.Texto("Status", x => x.StatusDescricao),
                Coluna<ConsultaLoteItemDto>.Decimal("Quantidade", x => x.Quantidade),
                Coluna<ConsultaLoteItemDto>.Decimal("Utilizada", x => x.Utilizada),
                Coluna<ConsultaLoteItemDto>.Decimal("Saldo", x => x.Saldo),
                Coluna<ConsultaLoteItemDto>.Texto("Prateleiras", x => x.Prateleiras),
                Coluna<ConsultaLoteItemDto>.Inteiro("Inspeções", x => x.QtdInspecoes)
            };
            var totais = new object?[] { t.QtdLotes, "TOTAL", null, null, null, null, null, null, t.Quantidade, t.Utilizada, t.Saldo, null, null };
            return RelatorioExcel.Gerar("Consulta de lotes", colunas, r.Itens, totais);
        }
    }
}
