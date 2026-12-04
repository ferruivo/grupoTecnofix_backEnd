namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Filtro comum dos relatorios (querystring). Cada relatorio usa so os campos que fazem sentido
    /// para ele e herda deste DTO para acrescentar filtros proprios. DataInicio/DataFim sao inclusivos.
    /// </summary>
    public class RelatorioFiltroDto
    {
        public DateTime? DataInicio { get; set; }
        public DateTime? DataFim { get; set; }
        public int? IdCliente { get; set; }
        public int? IdFornecedor { get; set; }
        public int? IdVendedor { get; set; }
        public int? IdGrupo { get; set; }
        public int? IdProduto { get; set; }
    }
}
