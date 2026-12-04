namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Filtro dos relatorios Fechamento por Item / Fechamento por Grupo / Vendas por Grupo.
    /// DataInicio/DataFim (inclusivos), IdProduto (so Fechamento por Item) e Grupo (so os de grupo).
    /// Grupo = codigo do grupo do produto: no legado e o 2o segmento do codigo do produto
    /// (mascara 99.999.999.99.99 -> SUBSTRING(codigo,4,3)); nao existe tabela de grupos.
    /// Os demais campos de <see cref="RelatorioFiltroDto"/> (cliente, fornecedor, vendedor, IdGrupo) sao ignorados.
    /// </summary>
    public class ItensGrupoFiltroDto : RelatorioFiltroDto
    {
        public string? Grupo { get; set; }
        /// <summary>Fechamento por Item: true = analitico (item x NF), false = sintetico (totais por produto).</summary>
        public bool Analitico { get; set; }
    }

    public class GrupoProdutoLookupDto
    {
        public string Codigo { get; set; } = "";
        public int QtdProdutos { get; set; }
    }

    // ---- Fechamento por Item ----
    public class FechamentoItemSinteticoDto
    {
        public int IdProduto { get; set; }
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        public decimal Quantidade { get; set; }
        /// <summary>Soma de (ValorProduto - ValorDesconto) dos itens de NF de venda.</summary>
        public decimal Total { get; set; }
    }

    public class FechamentoItemAnaliticoDto
    {
        public int IdProduto { get; set; }
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        public long NumeroNota { get; set; }
        public DateOnly DataEmissao { get; set; }
        public int? IdCliente { get; set; }
        public string Cliente { get; set; } = "";
        public decimal Quantidade { get; set; }
        public decimal Total { get; set; }
    }

    public class FechamentoItemTotaisDto
    {
        public int QtdProdutos { get; set; }
        public int QtdNotas { get; set; }
        public decimal Quantidade { get; set; }
        public decimal Total { get; set; }
    }

    public class FechamentoItemDto
    {
        public bool Analitico { get; set; }
        public FechamentoItemTotaisDto Totais { get; set; } = new();
        /// <summary>Preenchido quando Analitico = false.</summary>
        public List<FechamentoItemSinteticoDto> Sinteticos { get; set; } = new();
        /// <summary>Preenchido quando Analitico = true.</summary>
        public List<FechamentoItemAnaliticoDto> Analiticos { get; set; } = new();
    }

    // ---- Fechamento por Grupo ----
    public class FechamentoGrupoItemDto
    {
        public string Grupo { get; set; } = "";
        public int IdProduto { get; set; }
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        public decimal Quantidade { get; set; }
        public decimal Total { get; set; }
    }

    public class FechamentoGrupoResumoDto
    {
        public string Grupo { get; set; } = "";
        public int QtdProdutos { get; set; }
        public decimal Quantidade { get; set; }
        public decimal Total { get; set; }
    }

    public class FechamentoGrupoTotaisDto
    {
        public int QtdGrupos { get; set; }
        public int QtdProdutos { get; set; }
        public decimal Quantidade { get; set; }
        public decimal Total { get; set; }
    }

    public class FechamentoGrupoDto
    {
        public FechamentoGrupoTotaisDto Totais { get; set; } = new();
        public List<FechamentoGrupoResumoDto> Grupos { get; set; } = new();
        public List<FechamentoGrupoItemDto> Itens { get; set; } = new();
    }

    // ---- Vendas por Grupo ----
    public class VendasGrupoItemDto
    {
        public int IdProduto { get; set; }
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        public decimal QuantidadeVendida { get; set; }
        public decimal Total { get; set; }
    }

    public class VendasGrupoTotaisDto
    {
        public int QtdProdutos { get; set; }
        public decimal QuantidadeVendida { get; set; }
        public decimal Total { get; set; }
    }

    public class VendasGrupoDto
    {
        public VendasGrupoTotaisDto Totais { get; set; } = new();
        public List<VendasGrupoItemDto> Itens { get; set; } = new();
    }
}
