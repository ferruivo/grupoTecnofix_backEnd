using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    /// <summary>
    /// Fechamento por Item (analitico/sintetico), Fechamento por Grupo e Vendas por Grupo.
    /// Divergencias do legado: (1) Vendas por Grupo (UVendasPorGrupo) nao filtrava status/CFOP (somava NF cancelada e de
    /// entrada) - aqui usa a regra de NF de venda dos demais; (2) a coluna "estoque atual" do legado nao foi portada
    /// (nao ha tabela de estoque no modelo novo; saldo e por lote); (3) o analitico do legado somava o total sem descontar
    /// o desconto - aqui os dois usam (ValorProduto - ValorDesconto).
    /// </summary>
    public class ItensGrupoService : IItensGrupoService
    {
        private readonly IItensGrupoRepository _repo;

        public ItensGrupoService(IItensGrupoRepository repo) => _repo = repo;

        private static void ValidarPeriodo(ItensGrupoFiltroDto f)
        {
            if (f.DataInicio.HasValue && f.DataFim.HasValue && f.DataInicio.Value.Date > f.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");
        }

        public Task<List<GrupoProdutoLookupDto>> GetGruposAsync(CancellationToken ct) => _repo.GetGruposAsync(ct);

        // ---- Fechamento por Item ----
        public async Task<FechamentoItemDto> GetFechamentoItemAsync(ItensGrupoFiltroDto f, CancellationToken ct)
        {
            ValidarPeriodo(f);
            var r = new FechamentoItemDto { Analitico = f.Analitico };
            if (f.Analitico)
            {
                r.Analiticos = await _repo.GetFechamentoItemAnaliticoAsync(f, ct);
                r.Totais = new FechamentoItemTotaisDto
                {
                    QtdProdutos = r.Analiticos.Select(x => x.IdProduto).Distinct().Count(),
                    QtdNotas = r.Analiticos.Select(x => x.NumeroNota).Distinct().Count(),
                    Quantidade = r.Analiticos.Sum(x => x.Quantidade),
                    Total = r.Analiticos.Sum(x => x.Total)
                };
            }
            else
            {
                r.Sinteticos = await _repo.GetFechamentoItemSinteticoAsync(f, ct);
                r.Totais = new FechamentoItemTotaisDto
                {
                    QtdProdutos = r.Sinteticos.Count,
                    Quantidade = r.Sinteticos.Sum(x => x.Quantidade),
                    Total = r.Sinteticos.Sum(x => x.Total)
                };
            }
            return r;
        }

        public async Task<byte[]> ExportFechamentoItemAsync(ItensGrupoFiltroDto f, CancellationToken ct)
        {
            var r = await GetFechamentoItemAsync(f, ct);
            var t = r.Totais;
            if (r.Analitico)
            {
                var colunas = new List<Coluna<FechamentoItemAnaliticoDto>>
                {
                    Coluna<FechamentoItemAnaliticoDto>.Texto("Código", x => x.Codigo),
                    Coluna<FechamentoItemAnaliticoDto>.Texto("Descrição", x => x.Descricao),
                    Coluna<FechamentoItemAnaliticoDto>.Inteiro("NF", x => x.NumeroNota),
                    Coluna<FechamentoItemAnaliticoDto>.Data("Emissão", x => x.DataEmissao),
                    Coluna<FechamentoItemAnaliticoDto>.Texto("Cliente", x => x.Cliente),
                    Coluna<FechamentoItemAnaliticoDto>.Decimal("Quantidade", x => x.Quantidade),
                    Coluna<FechamentoItemAnaliticoDto>.Decimal("Total", x => x.Total)
                };
                return RelatorioExcel.Gerar("Fechamento por Item (analítico)", colunas, r.Analiticos,
                    new object?[] { "TOTAL", null, t.QtdNotas, null, null, t.Quantidade, t.Total });
            }
            var cols = new List<Coluna<FechamentoItemSinteticoDto>>
            {
                Coluna<FechamentoItemSinteticoDto>.Texto("Código", x => x.Codigo),
                Coluna<FechamentoItemSinteticoDto>.Texto("Descrição", x => x.Descricao),
                Coluna<FechamentoItemSinteticoDto>.Decimal("Quantidade", x => x.Quantidade),
                Coluna<FechamentoItemSinteticoDto>.Decimal("Total", x => x.Total)
            };
            return RelatorioExcel.Gerar("Fechamento por Item", cols, r.Sinteticos,
                new object?[] { "TOTAL", null, t.Quantidade, t.Total });
        }

        // ---- Fechamento por Grupo ----
        public async Task<FechamentoGrupoDto> GetFechamentoGrupoAsync(ItensGrupoFiltroDto f, CancellationToken ct)
        {
            ValidarPeriodo(f);
            var itens = await _repo.GetFechamentoGrupoAsync(f, ct);
            var grupos = itens.GroupBy(i => i.Grupo).OrderBy(g => g.Key)
                .Select(g => new FechamentoGrupoResumoDto
                {
                    Grupo = g.Key,
                    QtdProdutos = g.Count(),
                    Quantidade = g.Sum(x => x.Quantidade),
                    Total = g.Sum(x => x.Total)
                }).ToList();
            return new FechamentoGrupoDto
            {
                Itens = itens,
                Grupos = grupos,
                Totais = new FechamentoGrupoTotaisDto
                {
                    QtdGrupos = grupos.Count,
                    QtdProdutos = itens.Count,
                    Quantidade = itens.Sum(i => i.Quantidade),
                    Total = itens.Sum(i => i.Total)
                }
            };
        }

        public async Task<byte[]> ExportFechamentoGrupoAsync(ItensGrupoFiltroDto f, CancellationToken ct)
        {
            var r = await GetFechamentoGrupoAsync(f, ct);
            var colunas = new List<Coluna<FechamentoGrupoItemDto>>
            {
                Coluna<FechamentoGrupoItemDto>.Texto("Grupo", x => x.Grupo),
                Coluna<FechamentoGrupoItemDto>.Texto("Código", x => x.Codigo),
                Coluna<FechamentoGrupoItemDto>.Texto("Descrição", x => x.Descricao),
                Coluna<FechamentoGrupoItemDto>.Decimal("Quantidade", x => x.Quantidade),
                Coluna<FechamentoGrupoItemDto>.Decimal("Total", x => x.Total)
            };
            return RelatorioExcel.Gerar("Fechamento por Grupo", colunas, r.Itens,
                new object?[] { "TOTAL", null, null, r.Totais.Quantidade, r.Totais.Total });
        }

        // ---- Vendas por Grupo ----
        public async Task<VendasGrupoDto> GetVendasGrupoAsync(ItensGrupoFiltroDto f, CancellationToken ct)
        {
            ValidarPeriodo(f);
            var itens = await _repo.GetVendasGrupoAsync(f, ct);
            return new VendasGrupoDto
            {
                Itens = itens,
                Totais = new VendasGrupoTotaisDto
                {
                    QtdProdutos = itens.Count,
                    QuantidadeVendida = itens.Sum(i => i.QuantidadeVendida),
                    Total = itens.Sum(i => i.Total)
                }
            };
        }

        public async Task<byte[]> ExportVendasGrupoAsync(ItensGrupoFiltroDto f, CancellationToken ct)
        {
            var r = await GetVendasGrupoAsync(f, ct);
            var colunas = new List<Coluna<VendasGrupoItemDto>>
            {
                Coluna<VendasGrupoItemDto>.Texto("Código", x => x.Codigo),
                Coluna<VendasGrupoItemDto>.Texto("Descrição", x => x.Descricao),
                Coluna<VendasGrupoItemDto>.Decimal("Qtd. vendida", x => x.QuantidadeVendida),
                Coluna<VendasGrupoItemDto>.Decimal("Total", x => x.Total)
            };
            return RelatorioExcel.Gerar("Vendas por Grupo", colunas, r.Itens,
                new object?[] { "TOTAL", null, r.Totais.QuantidadeVendida, r.Totais.Total });
        }
    }
}
