namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>Total de vendas (NF de venda) de um dia; uso interno repositorio -> servico.</summary>
    public class VendaDiaDto
    {
        public DateOnly Data { get; set; }
        public decimal Valor { get; set; }
        public int QtdNotas { get; set; }
    }

    /// <summary>Ponto de um grafico de vendas (tabela + barra).</summary>
    public class GraficoVendasPontoDto
    {
        public string Rotulo { get; set; } = "";
        public decimal Valor { get; set; }
        public int QtdNotas { get; set; }
    }

    // ---------- (a) Vendas por mes ----------
    /// <summary>Ano (obrigatorio) e Mes (1-12; nulo/0 = ano todo, agrupado por mes; senao agrupado por dia).</summary>
    public class GraficoVendasMesFiltroDto
    {
        public int Ano { get; set; }
        public int? Mes { get; set; }
    }

    public class GraficoVendasMesDto
    {
        public int Ano { get; set; }
        public int? Mes { get; set; }
        /// <summary>"mes" (ano todo, 12 pontos) ou "dia" (so dias com venda, como no legado).</summary>
        public string Agrupamento { get; set; } = "mes";
        public decimal Total { get; set; }
        public int TotalNotas { get; set; }
        public List<GraficoVendasPontoDto> Itens { get; set; } = new();
    }

    // ---------- (b) Vendas x Cliente anual ----------
    /// <summary>AnoInicial/AnoFinal (AnoFinal omitido = AnoInicial; max 30 anos). IdCliente nulo = todos.</summary>
    public class GraficoVendasClienteFiltroDto
    {
        public int AnoInicial { get; set; }
        public int? AnoFinal { get; set; }
        public int? IdCliente { get; set; }
    }

    public class GraficoVendasClienteDto
    {
        public int? IdCliente { get; set; }
        public string Cliente { get; set; } = "Todos os clientes";
        public decimal Total { get; set; }
        public int TotalNotas { get; set; }
        public List<GraficoVendasPontoDto> Itens { get; set; } = new();
    }

    // ---------- (c) Vendas x Cliente comparativo de 2 periodos ----------
    public class GraficoVendasClientePeriodosFiltroDto
    {
        public DateTime? Inicio1 { get; set; }
        public DateTime? Fim1 { get; set; }
        public DateTime? Inicio2 { get; set; }
        public DateTime? Fim2 { get; set; }
        public int? IdCliente { get; set; }
    }

    public class GraficoVendasPeriodoDto
    {
        public string Rotulo { get; set; } = "";
        public DateOnly Inicio { get; set; }
        public DateOnly Fim { get; set; }
        public decimal Valor { get; set; }
        public int QtdNotas { get; set; }
    }

    public class GraficoVendasClientePeriodosDto
    {
        public int? IdCliente { get; set; }
        public string Cliente { get; set; } = "Todos os clientes";
        public List<GraficoVendasPeriodoDto> Periodos { get; set; } = new();
        /// <summary>Diferenca (periodo 2 - periodo 1).</summary>
        public decimal Diferenca { get; set; }
        /// <summary>Variacao % do periodo 2 sobre o 1; nulo quando o periodo 1 e zero.</summary>
        public decimal? VariacaoPercentual { get; set; }
    }
}
