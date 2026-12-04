using System.Text.Json.Serialization;

namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>Tipos derivados da movimentacao de estoque (AJUSTE do legado nao e derivavel; ver MovimentacaoEstoqueRepository).</summary>
    public static class MovimentacaoEstoqueTipos
    {
        public const string Entrada = "ENTRADA";
        public const string Saida = "SAIDA";
        public const string Devolucao = "DEVOLUCAO";
        public static readonly string[] Todos = { Entrada, Saida, Devolucao };
    }

    /// <summary>
    /// Filtros: DataInicio/DataFim (OBRIGATORIOS, inclusivos), IdProduto, Tipo (ENTRADA|SAIDA|DEVOLUCAO), IdLote.
    /// Paginado (PageSize max 200).
    /// </summary>
    public class MovimentacaoEstoqueFiltroDto : RelatorioFiltroDto
    {
        public string? Tipo { get; set; }
        public int? IdLote { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }

    public class MovimentacaoEstoqueItemDto
    {
        public DateOnly Data { get; set; }
        /// <summary>ENTRADA | SAIDA | DEVOLUCAO.</summary>
        public string Tipo { get; set; } = "";
        public int IdProduto { get; set; }
        public string CodigoProduto { get; set; } = "";
        public string Produto { get; set; } = "";
        public int? IdLote { get; set; }
        /// <summary>Com sinal: positivo entra no estoque, negativo sai.</summary>
        public decimal Quantidade { get; set; }
        /// <summary>Origem: "NF COMPRA" | "CONSUMO LOTE" | "NF DEVOLUCAO VENDA" | "NF DEVOLUCAO COMPRA".</summary>
        public string Origem { get; set; } = "";
        /// <summary>Numero da NF (compra, venda ou devolucao), quando houver.</summary>
        public long? NumeroNota { get; set; }
        public int? IdPedidoCompra { get; set; }
        public int? IdPedidoVenda { get; set; }
        public int? ItemPedido { get; set; }
        /// <summary>Saida: "LIBERADO" (alocado, aguardando separacao) | "SEPARADO" | "FATURADO"; demais tipos nulo.</summary>
        public string? Situacao { get; set; }
        public string? Usuario { get; set; }
        /// <summary>Saldo acumulado do produto apos a linha. So preenchido com IdProduto e sem filtro de tipo/lote.</summary>
        public decimal? Saldo { get; set; }
        [JsonIgnore] public int Ordem { get; set; }
        [JsonIgnore] public long OrigemId { get; set; }
    }

    public class MovimentacaoEstoqueTotaisDto
    {
        public int QtdLinhas { get; set; }
        public decimal TotalEntradas { get; set; }
        /// <summary>Soma das quantidades negativas, em modulo.</summary>
        public decimal TotalSaidas { get; set; }
        /// <summary>Entradas - saidas dentro do filtro.</summary>
        public decimal Liquido { get; set; }
        /// <summary>Saldo do produto no inicio do periodo (so com IdProduto e sem filtro de tipo/lote).</summary>
        public decimal? SaldoInicial { get; set; }
    }

    public class MovimentacaoEstoqueDto
    {
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalItems { get; set; }
        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalItems / PageSize);
        public MovimentacaoEstoqueTotaisDto Totais { get; set; } = new();
        public List<MovimentacaoEstoqueItemDto> Items { get; set; } = new();
    }
}
