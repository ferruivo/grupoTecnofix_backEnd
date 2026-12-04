namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Filtros usados: DataInicio, DataFim, IdCliente, IdVendedor (vendedor interno do cliente) e SomenteVendas.
    /// DIVERGENCIA DO LEGADO: o item de menu "Faturamento > Por estado" existe em UPrincipal.dfm (Porestado1)
    /// mas NAO tem handler (OnClick) - nunca foi implementado. A regra abaixo e uma definicao nova:
    /// UF = Municipio.Uf do cadastro do cliente destinatario (Cliente.IdMunicipio).
    /// </summary>
    public class FaturamentoEstadoFiltroDto : RelatorioFiltroDto
    {
        /// <summary>true = so NFs cujo CFOP tem Venda = 'S'.</summary>
        public bool SomenteVendas { get; set; }
        /// <summary>Opcional: restringe o relatorio (totais, itens e cidades) a uma UF (ex.: "SP").</summary>
        public string? Uf { get; set; }
    }

    public class FaturamentoEstadoCidadeDto
    {
        public string Uf { get; set; } = "";
        public int IdMunicipio { get; set; }
        public string Cidade { get; set; } = "";
        public int QtdNotas { get; set; }
        public int QtdClientes { get; set; }
        public decimal ValorProdutos { get; set; }
        public decimal ValorNota { get; set; }
        /// <summary>Participacao do valor das notas da cidade no total geral do relatorio (0 a 100).</summary>
        public decimal Percentual { get; set; }
    }

    public class FaturamentoEstadoItemDto
    {
        public string Uf { get; set; } = "";
        public int QtdNotas { get; set; }
        public int QtdClientes { get; set; }
        public decimal ValorProdutos { get; set; }
        public decimal ValorNota { get; set; }
        /// <summary>Participacao do valor das notas da UF no total (0 a 100).</summary>
        public decimal Percentual { get; set; }
    }

    public class FaturamentoEstadoTotaisDto
    {
        public int QtdUfs { get; set; }
        public int QtdNotas { get; set; }
        public int QtdClientes { get; set; }
        public decimal ValorProdutos { get; set; }
        public decimal ValorNota { get; set; }
    }

    public class FaturamentoEstadoDto
    {
        public FaturamentoEstadoTotaisDto Totais { get; set; } = new();
        public List<FaturamentoEstadoItemDto> Itens { get; set; } = new();
        /// <summary>Detalhamento por cidade (municipio do cadastro do cliente), ordenado por UF e valor desc.</summary>
        public List<FaturamentoEstadoCidadeDto> Cidades { get; set; } = new();
    }

    /// <summary>Linha por NF vinda do repositorio (agregacao por UF e feita no service).</summary>
    public class FaturamentoEstadoNotaDto
    {
        public string Uf { get; set; } = "";
        public int IdMunicipio { get; set; }
        public string Cidade { get; set; } = "";
        public int IdCliente { get; set; }
        public decimal ValorProdutos { get; set; }
        public decimal ValorNota { get; set; }
    }
}
