namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Filtro das Estatisticas de Vendas por Cliente / por Vendedor.
    /// Usa DataInicio/DataFim (inclusivos), IdVendedor (vendedor EXTERNO do cadastro do cliente; so no relatorio por vendedor)
    /// e Qtd (ranking dos N maiores clientes; padrao 10, max 500). Demais campos do filtro base sao ignorados.
    /// </summary>
    public class EstatisticaClientesFiltroDto : RelatorioFiltroDto
    {
        public int Qtd { get; set; } = 10;
    }

    /// <summary>Filtro da Estatistica por Periodo/Vendedor: DataInicio, DataFim, IdVendedor (opcional).</summary>
    public class EstatisticaPeriodoFiltroDto : RelatorioFiltroDto { }

    /// <summary>Linha "enxuta" de NF de venda usada para agregar as estatisticas (uso interno repositorio -> servico).</summary>
    public class EstatisticaNotaDto
    {
        public int IdCliente { get; set; }
        public string Cliente { get; set; } = "";
        public int IdVendedor { get; set; }
        public string Vendedor { get; set; } = "";
        public DateOnly DataEmissao { get; set; }
        public decimal ValorNota { get; set; }
    }

    public class EstatisticaClienteItemDto
    {
        public int Posicao { get; set; }
        public int IdCliente { get; set; }
        public string Cliente { get; set; } = "";
        public string Vendedor { get; set; } = "";
        public int QtdNotas { get; set; }
        public decimal ValorTotal { get; set; }
        public decimal TicketMedio { get; set; }
        /// <summary>% sobre o total vendido de TODOS os clientes do periodo (nao so do top N).</summary>
        public decimal Percentual { get; set; }
        /// <summary>% acumulado ate esta posicao do ranking.</summary>
        public decimal PercentualAcumulado { get; set; }
    }

    public class EstatisticaClientesDto
    {
        /// <summary>Total do periodo considerando todos os clientes (base do Percentual).</summary>
        public decimal TotalGeral { get; set; }
        public int TotalClientes { get; set; }
        public int TotalNotas { get; set; }
        /// <summary>Soma dos clientes exibidos (top N).</summary>
        public decimal TotalExibido { get; set; }
        public string? Vendedor { get; set; }
        public List<EstatisticaClienteItemDto> Itens { get; set; } = new();
    }

    /// <summary>Um ponto da serie mensal (pronta para grafico).</summary>
    public class EstatisticaSeriePontoDto
    {
        /// <summary>Formato "MM/yyyy".</summary>
        public string Competencia { get; set; } = "";
        public decimal Total { get; set; }
        public int QtdNotas { get; set; }
        public int QtdClientes { get; set; }
    }

    /// <summary>Linha do cruzado cliente x mes; Valores segue a ordem de <see cref="EstatisticaPeriodoDto.Meses"/>.</summary>
    public class EstatisticaPeriodoClienteDto
    {
        public int IdCliente { get; set; }
        public string Cliente { get; set; } = "";
        public string Vendedor { get; set; } = "";
        public List<decimal> Valores { get; set; } = new();
        public decimal Total { get; set; }
    }

    /// <summary>Serie por vendedor (mesma ordem de Meses) para grafico de linhas/barras empilhadas.</summary>
    public class EstatisticaSerieVendedorDto
    {
        public string Vendedor { get; set; } = "";
        public List<decimal> Valores { get; set; } = new();
        public decimal Total { get; set; }
    }

    public class EstatisticaPeriodoDto
    {
        public decimal TotalGeral { get; set; }
        public int TotalNotas { get; set; }
        public int TotalClientes { get; set; }
        /// <summary>Competencias ("MM/yyyy") de DataInicio ate DataFim, inclusive meses sem venda (valor 0).</summary>
        public List<string> Meses { get; set; } = new();
        /// <summary>Total geral por mes (serie pronta para grafico).</summary>
        public List<EstatisticaSeriePontoDto> Serie { get; set; } = new();
        public List<EstatisticaSerieVendedorDto> SerieVendedores { get; set; } = new();
        public List<EstatisticaPeriodoClienteDto> Clientes { get; set; } = new();
    }
}
