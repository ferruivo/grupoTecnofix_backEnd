namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Analise Produtos x Clientes (legado UFVendasPorCliente / Analise_ProdutosXClientes): quantidade vendida
    /// por produto em cada ano do intervalo AnoInicial..AnoFinal (legado: ate 12 anos, uma coluna por ano).
    /// Filtros usados: IdCliente (nulo/0 = todos os clientes) e SomenteVendas; DataInicio/DataFim sao ignorados.
    /// DIVERGENCIAS DO LEGADO: (1) o legado nao filtrava status da NF nem CFOP; aqui so entram NFs de saida
    /// AUTORIZADAS (e CFOP de venda se SomenteVendas); (2) no legado cliente 0 nao retornava nada (p_cli = 0);
    /// aqui 0/nulo = todos; (3) acrescentado o valor (Quantidade * Preco) alem da quantidade.
    /// </summary>
    public class FaturamentoClienteFiltroDto : RelatorioFiltroDto
    {
        public int? AnoInicial { get; set; }
        public int? AnoFinal { get; set; }
        public bool SomenteVendas { get; set; }
    }

    public class FaturamentoClienteItemDto
    {
        public int IdCliente { get; set; }
        public string Cliente { get; set; } = "";
        public int IdProduto { get; set; }
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        /// <summary>Quantidade por ano, na mesma ordem de FaturamentoClienteDto.Anos.</summary>
        public List<decimal> Quantidades { get; set; } = new();
        /// <summary>Valor (Quantidade * PrecoUnitario) por ano, mesma ordem de Anos.</summary>
        public List<decimal> Valores { get; set; } = new();
        public decimal QuantidadeTotal { get; set; }
        public decimal ValorTotal { get; set; }
    }

    public class FaturamentoClienteTotaisDto
    {
        public int QtdProdutos { get; set; }
        public List<decimal> Quantidades { get; set; } = new();
        public List<decimal> Valores { get; set; } = new();
        public decimal QuantidadeTotal { get; set; }
        public decimal ValorTotal { get; set; }
    }

    public class FaturamentoClienteDto
    {
        public List<int> Anos { get; set; } = new();
        public FaturamentoClienteTotaisDto Totais { get; set; } = new();
        public List<FaturamentoClienteItemDto> Itens { get; set; } = new();
    }

    /// <summary>Linha por item de NF vinda do repositorio (agregacao por produto/ano e feita no service).</summary>
    public class FaturamentoClienteLinhaDto
    {
        public int Ano { get; set; }
        public int IdCliente { get; set; }
        public string Cliente { get; set; } = "";
        public int IdProduto { get; set; }
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        public decimal Quantidade { get; set; }
        public decimal Valor { get; set; }
    }
}
