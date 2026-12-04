namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Filtros: DataInicio, DataFim, IdVendedor (vendedor interno do cadastro do cliente), IdSegmento e
    /// SomenteVendas. IdCliente tambem e respeitado. Demais campos do filtro base sao ignorados.
    /// DIVERGENCIA DO LEGADO: o legado filtrava clientes.segmento (texto livre: AGRICOLA, AUTOMOTIVO, COLAS...);
    /// o banco novo nao tem coluna de segmento - usa-se Cliente.IdOrigem (ORIGENS_CADASTRO) como segmento.
    /// </summary>
    public class VendasSegmentoFiltroDto : RelatorioFiltroDto
    {
        /// <summary>ID da origem de cadastro usada como segmento (nulo = todos os segmentos).</summary>
        public int? IdSegmento { get; set; }

        /// <summary>true = so NFs cujo CFOP tem Venda = 'S'. (O legado nao filtrava CFOP; so status 'N'.)</summary>
        public bool SomenteVendas { get; set; }
    }

    /// <summary>Linha analitica = item de NF (legado: numeronota, item, codigo, quantidade, preco, total).</summary>
    public class VendasSegmentoItemDto
    {
        public long IdNotaFiscal { get; set; }
        public long NumeroNota { get; set; }
        public DateOnly DataEmissao { get; set; }
        public int? IdCliente { get; set; }
        public string Cliente { get; set; } = "";
        public int? IdSegmento { get; set; }
        public string Segmento { get; set; } = "";
        public int Item { get; set; }
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        public decimal Quantidade { get; set; }
        public decimal PrecoUnitario { get; set; }
        /// <summary>Quantidade * PrecoUnitario (mesmo calculo do legado).</summary>
        public decimal Total { get; set; }
    }

    public class VendasSegmentoResumoDto
    {
        public int? IdSegmento { get; set; }
        public string Segmento { get; set; } = "";
        public int QtdNotas { get; set; }
        public int QtdClientes { get; set; }
        public decimal Quantidade { get; set; }
        public decimal Total { get; set; }
    }

    public class VendasSegmentoTotaisDto
    {
        public int QtdNotas { get; set; }
        public int QtdClientes { get; set; }
        public int QtdItens { get; set; }
        public decimal Quantidade { get; set; }
        public decimal Total { get; set; }
    }

    public class VendasSegmentoDto
    {
        public VendasSegmentoTotaisDto Totais { get; set; } = new();
        public List<VendasSegmentoResumoDto> Segmentos { get; set; } = new();
        public List<VendasSegmentoItemDto> Itens { get; set; } = new();
    }
}
