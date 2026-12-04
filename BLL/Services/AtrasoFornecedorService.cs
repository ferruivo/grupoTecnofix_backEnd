using System.Globalization;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    /// <summary>
    /// Atraso de Fornecedores (legado uAtraso_fornecedores / Atraso_fornecedor e _Individual).
    /// Regra legada: entrega = item de pedido de compra com lote recebido (data_entrada); atraso = data_entrada - previsao
    /// (ci.entrega) em dias; "fora do prazo" quando atraso &gt;= tolerancia; individual: total, no prazo, fora do prazo e
    /// media = (total - fora) / total * 100 (% no prazo).
    /// Adaptacao: previsao = PedidosCompraIten.DataEntrega (nullable); entregue = 1a Lote.DataEntrada do item no periodo
    /// (legado agrupava por pedido+item). Itens SEM previsao nao tem como medir atraso: ficam fora das listas/contagens
    /// e sao informados em SemPrevisao. Divergencias: (1) tolerancia minima 1 (no legado 0 marcava entregas em dia como
    /// atraso); entregas antecipadas/no dia nunca sao fora do prazo; (2) o periodo da individual filtra pela data de
    /// entrada do lote, como a geral (o legado filtrava pela previsao); (3) o filtro legado "Fechado='S'" e de
    /// retrabalho nao existem no novo modelo (Lote nao tem esses campos).
    /// </summary>
    public class AtrasoFornecedorService : IAtrasoFornecedorService
    {
        private static readonly CultureInfo Pt = new("pt-BR");
        private readonly IAtrasoFornecedorRepository _repo;

        public AtrasoFornecedorService(IAtrasoFornecedorRepository repo) => _repo = repo;

        private static (DateOnly ini, DateOnly fim) Validar(AtrasoFornecedorFiltroDto f)
        {
            if (f.DataInicio is null || f.DataFim is null) throw new BadRequestException("Informe o período.");
            var ini = DateOnly.FromDateTime(f.DataInicio.Value);
            var fim = DateOnly.FromDateTime(f.DataFim.Value);
            if (ini > fim) throw new BadRequestException("Data inicial não pode ser maior que a data final.");
            if (f.Tolerancia < 1) throw new BadRequestException("Tolerância deve ser de no mínimo 1 dia.");
            return (ini, fim);
        }

        private static decimal Pct(int parte, int total) => total == 0 ? 0 : Math.Round((decimal)parte / total * 100, 2);

        private static List<AtrasoFornecedorItemDto> Classificar(IEnumerable<AtrasoFornecedorEntregaBrutaDto> brutas, int tol)
            => brutas.Where(b => b.Previsao.HasValue).Select(b =>
            {
                var dias = b.Entregue.DayNumber - b.Previsao!.Value.DayNumber;
                return new AtrasoFornecedorItemDto
                {
                    IdFornecedor = b.IdFornecedor,
                    Fornecedor = b.Fornecedor ?? "",
                    IdPedidoCompra = b.IdPedidoCompra,
                    Item = b.Item,
                    Previsao = b.Previsao.Value,
                    Entregue = b.Entregue,
                    DiasAtraso = dias,
                    ForaPrazo = dias >= tol
                };
            }).ToList();

        private static AtrasoFornecedorResumoDto Resumo(int id, string nome, List<AtrasoFornecedorItemDto> l)
        {
            var fora = l.Count(x => x.ForaPrazo);
            return new AtrasoFornecedorResumoDto
            {
                IdFornecedor = id,
                Fornecedor = nome,
                Total = l.Count,
                ForaPrazo = fora,
                NoPrazo = l.Count - fora,
                PercNoPrazo = Pct(l.Count - fora, l.Count),
                MediaDiasAtraso = l.Count == 0 ? 0 : Math.Round((decimal)l.Average(x => x.DiasAtraso), 2)
            };
        }

        public async Task<AtrasoFornecedorGeralDto> GetGeralAsync(AtrasoFornecedorFiltroDto f, CancellationToken ct)
        {
            var (ini, fim) = Validar(f);
            var idf = f.IdFornecedor is > 0 ? f.IdFornecedor : null;
            var brutas = await _repo.GetEntregasAsync(ini, fim, idf, ct);
            var todos = Classificar(brutas, f.Tolerancia);

            return new AtrasoFornecedorGeralDto
            {
                DataInicio = ini,
                DataFim = fim,
                Tolerancia = f.Tolerancia,
                TotalEntregas = todos.Count,
                SemPrevisao = brutas.Count(b => !b.Previsao.HasValue),
                TotalForaPrazo = todos.Count(x => x.ForaPrazo),
                Itens = todos.Where(x => x.ForaPrazo)
                    .OrderBy(x => x.Fornecedor, StringComparer.OrdinalIgnoreCase).ThenByDescending(x => x.DiasAtraso).ToList(),
                Fornecedores = todos.GroupBy(x => x.IdFornecedor)
                    .Select(g => Resumo(g.Key, g.First().Fornecedor, g.ToList()))
                    .Where(r => r.ForaPrazo > 0)
                    .OrderBy(r => r.PercNoPrazo).ThenBy(r => r.Fornecedor, StringComparer.OrdinalIgnoreCase).ToList()
            };
        }

        public async Task<AtrasoFornecedorIndividualDto> GetIndividualAsync(AtrasoFornecedorFiltroDto f, CancellationToken ct)
        {
            var (ini, fim) = Validar(f);
            if (f.IdFornecedor is not > 0) throw new BadRequestException("Informe o fornecedor.");
            var idf = f.IdFornecedor.Value;
            var nome = await _repo.GetNomeFornecedorAsync(idf, ct) ?? throw new BadRequestException("Fornecedor não encontrado.");
            var brutas = await _repo.GetEntregasAsync(ini, fim, idf, ct);
            var itens = Classificar(brutas, f.Tolerancia);
            var r = Resumo(idf, nome, itens);

            var meses = new List<AtrasoFornecedorMesDto>();
            foreach (var g in itens.GroupBy(x => new DateOnly(x.Entregue.Year, x.Entregue.Month, 1)).OrderBy(g => g.Key))
                meses.Add(new AtrasoFornecedorMesDto
                {
                    Mes = g.Key.ToString("MM/yyyy", Pt),
                    Rotulo = g.Key.ToString("MMM/yyyy", Pt).Replace(".", "").ToUpperInvariant(),
                    NoPrazo = g.Count(x => !x.ForaPrazo),
                    ForaPrazo = g.Count(x => x.ForaPrazo)
                });

            return new AtrasoFornecedorIndividualDto
            {
                DataInicio = ini,
                DataFim = fim,
                Tolerancia = f.Tolerancia,
                IdFornecedor = idf,
                Fornecedor = nome,
                Total = r.Total,
                NoPrazo = r.NoPrazo,
                ForaPrazo = r.ForaPrazo,
                PercNoPrazo = r.PercNoPrazo,
                MediaDiasAtraso = r.MediaDiasAtraso,
                SemPrevisao = brutas.Count(b => !b.Previsao.HasValue),
                Meses = meses,
                Itens = itens.OrderBy(x => x.Entregue).ThenBy(x => x.IdPedidoCompra).ThenBy(x => x.Item).ToList()
            };
        }

        public async Task<byte[]> ExportAsync(AtrasoFornecedorFiltroDto f, CancellationToken ct)
        {
            if (f.Individual)
            {
                var r = await GetIndividualAsync(f, ct);
                var cols = new List<Coluna<AtrasoFornecedorItemDto>>
                {
                    Coluna<AtrasoFornecedorItemDto>.Inteiro("Pedido", x => x.IdPedidoCompra),
                    Coluna<AtrasoFornecedorItemDto>.Inteiro("Item", x => x.Item),
                    Coluna<AtrasoFornecedorItemDto>.Data("Previsão", x => x.Previsao),
                    Coluna<AtrasoFornecedorItemDto>.Data("Entregue", x => x.Entregue),
                    Coluna<AtrasoFornecedorItemDto>.Inteiro("Dias de atraso", x => x.DiasAtraso),
                    Coluna<AtrasoFornecedorItemDto>.Texto("Situação", x => x.ForaPrazo ? "Fora do prazo" : "No prazo")
                };
                var totais = new object?[] { $"TOTAL {r.Total} | no prazo {r.NoPrazo} | fora {r.ForaPrazo} | {r.PercNoPrazo.ToString("0.##", Pt)}% no prazo" };
                return RelatorioExcel.Gerar("Atraso - " + r.Fornecedor, cols, r.Itens, totais);
            }

            var g = await GetGeralAsync(f, ct);
            var colunas = new List<Coluna<AtrasoFornecedorItemDto>>
            {
                Coluna<AtrasoFornecedorItemDto>.Texto("Fornecedor", x => x.Fornecedor),
                Coluna<AtrasoFornecedorItemDto>.Inteiro("Pedido", x => x.IdPedidoCompra),
                Coluna<AtrasoFornecedorItemDto>.Inteiro("Item", x => x.Item),
                Coluna<AtrasoFornecedorItemDto>.Data("Previsão", x => x.Previsao),
                Coluna<AtrasoFornecedorItemDto>.Data("Entregue", x => x.Entregue),
                Coluna<AtrasoFornecedorItemDto>.Inteiro("Dias de atraso", x => x.DiasAtraso)
            };
            return RelatorioExcel.Gerar("Atraso de fornecedores", colunas, g.Itens);
        }
    }
}
