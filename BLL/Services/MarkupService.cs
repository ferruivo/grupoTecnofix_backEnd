using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class MarkupService : IMarkupService
    {
        private readonly IMarkupRepository _repo;

        public MarkupService(IMarkupRepository repo) => _repo = repo;

        private static decimal Indice(decimal venda, decimal custo) => custo == 0 ? 0 : Math.Round(venda / custo, 4);

        private static MarkupTotaisDto Totais(IReadOnlyCollection<MarkupItemDto> comCusto)
        {
            var venda = comCusto.Sum(x => x.TotalVenda);
            var custo = comCusto.Sum(x => x.TotalCusto ?? 0);
            return new MarkupTotaisDto { QtdItens = comCusto.Count, TotalVenda = venda, TotalCusto = custo, Indice = Indice(venda, custo) };
        }

        private static MarkupSemCustoDto SemCusto(IReadOnlyCollection<MarkupItemDto> sem)
            => new() { Qtd = sem.Count, TotalVenda = sem.Sum(x => x.TotalVenda), Itens = sem.ToList() };

        public async Task<MarkupDto> GetPeriodoAsync(MarkupFiltroDto filtro, CancellationToken ct)
        {
            if (!filtro.DataInicio.HasValue || !filtro.DataFim.HasValue)
                throw new BadRequestException("Informe a data inicial e a data final.");
            if (filtro.DataInicio.Value.Date > filtro.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");

            var todos = await _repo.GetItensAsync(filtro.DataInicio.Value, filtro.DataFim.Value, filtro.IdVendedor, ct);
            var com = todos.Where(x => x.CustoUnitario.HasValue).ToList();
            var sem = todos.Where(x => !x.CustoUnitario.HasValue).ToList();
            return new MarkupDto { Itens = com, Totais = Totais(com), SemCusto = SemCusto(sem) };
        }

        public async Task<byte[]> ExportPeriodoAsync(MarkupFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetPeriodoAsync(filtro, ct);
            var colunas = new List<Coluna<MarkupItemDto>>
            {
                Coluna<MarkupItemDto>.Inteiro("NF", x => x.NumeroNota),
                Coluna<MarkupItemDto>.Data("Emissão", x => x.Emissao),
                Coluna<MarkupItemDto>.Texto("Cliente", x => x.Cliente),
                Coluna<MarkupItemDto>.Texto("Produto", x => x.Produto),
                Coluna<MarkupItemDto>.Texto("Descrição", x => x.Descricao),
                Coluna<MarkupItemDto>.Decimal("Qtd", x => x.Quantidade),
                Coluna<MarkupItemDto>.Decimal("Venda unit.", x => x.VendaUnitario),
                Coluna<MarkupItemDto>.Decimal("IPI %", x => x.Ipi),
                Coluna<MarkupItemDto>.Decimal("Total venda", x => x.TotalVenda),
                Coluna<MarkupItemDto>.Decimal("Custo unit.", x => x.CustoUnitario),
                Coluna<MarkupItemDto>.Decimal("Total custo", x => x.TotalCusto),
                Coluna<MarkupItemDto>.Decimal("Índice", x => x.Indice),
                Coluna<MarkupItemDto>.Texto("Vendedor", x => x.Vendedor)
            };
            var t = r.Totais;
            var totais = new object?[] { "Total Geral", "", "", "", "", "", "", "", t.TotalVenda, "", t.TotalCusto, t.Indice, "" };
            return RelatorioExcel.Gerar("Markup", colunas, r.Itens, totais);
        }

        public async Task<MarkupAnualDto> GetAnualAsync(MarkupAnualFiltroDto filtro, CancellationToken ct)
        {
            if (filtro.Ano < 2000 || filtro.Ano > 2100) throw new BadRequestException("Informe um ano válido.");
            var todos = await _repo.GetItensAsync(new DateTime(filtro.Ano, 1, 1), new DateTime(filtro.Ano, 12, 31), filtro.IdVendedor, ct);
            var com = todos.Where(x => x.CustoUnitario.HasValue).ToList();
            var sem = todos.Where(x => !x.CustoUnitario.HasValue).ToList();
            var meses = Enumerable.Range(1, 12).Select(m =>
            {
                var c = com.Where(x => x.Emissao.Month == m).ToList();
                var s = sem.Where(x => x.Emissao.Month == m).ToList();
                var t = Totais(c);
                return new MarkupMesDto
                {
                    Mes = m, QtdItens = t.QtdItens, TotalVenda = t.TotalVenda, TotalCusto = t.TotalCusto, Indice = t.Indice,
                    QtdSemCusto = s.Count, VendaSemCusto = s.Sum(x => x.TotalVenda)
                };
            }).ToList();
            return new MarkupAnualDto { Ano = filtro.Ano, Meses = meses, Totais = Totais(com), SemCusto = SemCusto(sem) };
        }

        public async Task<byte[]> ExportAnualAsync(MarkupAnualFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetAnualAsync(filtro, ct);
            var colunas = new List<Coluna<MarkupMesDto>>
            {
                Coluna<MarkupMesDto>.Inteiro("Mês", x => x.Mes),
                Coluna<MarkupMesDto>.Inteiro("Itens", x => x.QtdItens),
                Coluna<MarkupMesDto>.Decimal("Total venda", x => x.TotalVenda),
                Coluna<MarkupMesDto>.Decimal("Total custo", x => x.TotalCusto),
                Coluna<MarkupMesDto>.Decimal("Índice", x => x.Indice),
                Coluna<MarkupMesDto>.Inteiro("Itens sem custo", x => x.QtdSemCusto),
                Coluna<MarkupMesDto>.Decimal("Venda sem custo", x => x.VendaSemCusto)
            };
            var t = r.Totais;
            var totais = new object?[] { "Total Geral", t.QtdItens, t.TotalVenda, t.TotalCusto, t.Indice, r.SemCusto.Qtd, r.SemCusto.TotalVenda };
            return RelatorioExcel.Gerar($"Markup {r.Ano}", colunas, r.Meses, totais);
        }
    }
}
