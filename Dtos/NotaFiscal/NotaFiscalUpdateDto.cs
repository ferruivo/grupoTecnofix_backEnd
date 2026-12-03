namespace GrupoTecnofix_Api.Dtos.NotaFiscal
{
    public class NotaFiscalUpdateDto
    {
        public long IdNotaFiscal { get; set; }

        public string? ChaveAcesso { get; set; }

        public string Status { get; set; } = string.Empty;

        public string? ProtocoloAutorizacao { get; set; }

        public DateTime? DataAutorizacao { get; set; }

        // Cabeçalho (mesmos nomes do CreateDto). Nulo = preserva o valor atual da nota.
        public string? TipoMovimento { get; set; }
        public int? Finalidade { get; set; }
        public string? TipoOperacao { get; set; }
        public DateOnly? DataEmissao { get; set; }
        public DateTime? DataSaidaEntrada { get; set; }
        public int? IdDestinatario { get; set; }
        public string? TipoDestinatario { get; set; }
        public int? IdPagamento { get; set; }
        public int? IdNaturezaOperacao { get; set; }
        public int? IdTransportadora { get; set; }
        public string? TipoFrete { get; set; }
        public string? Antt { get; set; }
        public string? Placa { get; set; }
        public string? UfPlaca { get; set; }
        public decimal? PesoLiquido { get; set; }
        public decimal? PesoBruto { get; set; }

        public decimal ValorFrete { get; set; }
        public decimal ValorSeguro { get; set; }
        public decimal ValorDesconto { get; set; }
        public decimal ValorDespesasAcessorias { get; set; }

        public string? Observacao { get; set; }
        public string? ObservacaoAdicional { get; set; }

        /// <summary>Chaves de acesso referenciadas (NFref). null = não altera; lista vazia = remove todas.</summary>
        public List<string>? ChavesReferenciadas { get; set; }

        /// <summary>Comércio exterior (exportação 7xxx / importação 3xxx). null = não altera.</summary>
        public NotaFiscalComercioExteriorDto? ComercioExterior { get; set; }

        public List<NotaFiscalItemUpdateDto> Itens { get; set; } = [];
    }

    public class NotaFiscalItemUpdateDto
    {
        /// <summary>0 = item novo; maior que 0 = atualiza o item existente da nota.</summary>
        public long IdNotaFiscalItem { get; set; }

        public int Item { get; set; }
        public int IdProduto { get; set; }
        public string? CodigoProduto { get; set; }
        public string? DescricaoProduto { get; set; }
        public string? Ncm { get; set; }
        public string? Cest { get; set; }
        public string? Cfop { get; set; }
        public string? Unidade { get; set; }
        public decimal PercentualIpi { get; set; }
        public decimal PercentualIcms { get; set; }
        public string? PedidoCliente { get; set; }
        public string? ItemPedidoCliente { get; set; }
        public int? IdConsumo { get; set; }

        public decimal Quantidade { get; set; }

        public decimal PrecoUnitario { get; set; }

        public decimal ValorProduto { get; set; }

        public decimal ValorDesconto { get; set; }

        public decimal ValorFrete { get; set; }

        public decimal ValorSeguro { get; set; }

        public decimal ValorOutrasDespesas { get; set; }

        public decimal ValorTotal { get; set; }

        public List<NotaFiscalItemTributoCreateDto> Tributos { get; set; } = [];

        /// <summary>Valores de importação do item (planilha do despachante).</summary>
        public NotaFiscalItemImportacaoDto? Importacao { get; set; }
    }
}
