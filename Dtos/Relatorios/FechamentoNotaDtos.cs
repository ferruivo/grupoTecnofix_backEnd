namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>Filtros usados: DataInicio, DataFim, IdCliente, IdProduto (NF com ao menos um item do produto) + SomenteVendas.
    /// IdFornecedor/IdVendedor/IdGrupo sao ignorados neste relatorio.</summary>
    public class FechamentoNotaFiltroDto : RelatorioFiltroDto
    {
        /// <summary>true = so NFs cujo CFOP (natureza da operacao) tem Venda = 'S'.</summary>
        public bool SomenteVendas { get; set; }
    }

    public class FechamentoNotaItemDto
    {
        public long IdNotaFiscal { get; set; }
        public long NumeroNota { get; set; }
        public int Serie { get; set; }
        public DateOnly DataEmissao { get; set; }
        public int? IdCliente { get; set; }
        public string Cliente { get; set; } = "";
        public string Cfop { get; set; } = "";
        public decimal ValorProdutos { get; set; }
        public decimal ValorFrete { get; set; }
        public decimal ValorIcms { get; set; }
        public decimal ValorIcmsSt { get; set; }
        public decimal ValorIpi { get; set; }
        public decimal ValorPis { get; set; }
        public decimal ValorCofins { get; set; }
        public decimal ValorNota { get; set; }
    }

    public class FechamentoNotaTotaisDto
    {
        public int QtdNotas { get; set; }
        public int QtdClientes { get; set; }
        public decimal ValorProdutos { get; set; }
        public decimal ValorFrete { get; set; }
        public decimal ValorIcms { get; set; }
        public decimal ValorIcmsSt { get; set; }
        public decimal ValorIpi { get; set; }
        public decimal ValorPis { get; set; }
        public decimal ValorCofins { get; set; }
        public decimal ValorNota { get; set; }
    }

    public class FechamentoNotaDto
    {
        public FechamentoNotaTotaisDto Totais { get; set; } = new();
        public List<FechamentoNotaItemDto> Itens { get; set; } = new();
    }
}
