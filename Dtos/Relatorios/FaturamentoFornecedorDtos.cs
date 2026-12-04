namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Filtros usados: DataInicio, DataFim, IdFornecedor (fornecedor de ORIGEM do material). Demais campos ignorados.
    /// Legado (UFaturamentoFornecedor): sempre somente NF de venda (status 'N' e CFOP venda='S'); aqui a regra e fixa.
    /// </summary>
    public class FaturamentoFornecedorFiltroDto : RelatorioFiltroDto
    {
    }

    public class FaturamentoFornecedorItemDto
    {
        /// <summary>Nulo = itens sem rastreio de lote/pedido de compra (sem consumo de lote).</summary>
        public int? IdFornecedor { get; set; }
        public string Fornecedor { get; set; } = "";
        public int QtdNotas { get; set; }
        public int QtdItens { get; set; }
        /// <summary>Soma de (ValorProduto - ValorDesconto) dos itens (legado: SUM(inf.total - inf.desconto)).</summary>
        public decimal Total { get; set; }
        /// <summary>Participacao (%) no total do periodo.</summary>
        public decimal Percentual { get; set; }
    }

    public class FaturamentoFornecedorTotaisDto
    {
        public int QtdFornecedores { get; set; }
        public int QtdNotas { get; set; }
        public int QtdItens { get; set; }
        public decimal Total { get; set; }
    }

    public class FaturamentoFornecedorDto
    {
        public FaturamentoFornecedorTotaisDto Totais { get; set; } = new();
        public List<FaturamentoFornecedorItemDto> Itens { get; set; } = new();
    }

    /// <summary>Linha crua (item de NF + fornecedor de origem) devolvida pelo repositorio; o service agrupa.</summary>
    public class FaturamentoFornecedorLinhaDto
    {
        public long IdNotaFiscal { get; set; }
        public int? IdFornecedor { get; set; }
        public decimal Valor { get; set; }
    }
}
