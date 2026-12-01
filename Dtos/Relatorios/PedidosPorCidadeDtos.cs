namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    public class PedidosPorCidadeFiltroDto
    {
        public DateTime? DataInicio { get; set; }
        public DateTime? DataFim { get; set; }
        public string? Uf { get; set; }
        public int? IdMunicipio { get; set; }
        public int? IdVendedor { get; set; }
    }

    public class PedidosPorCidadeItemDto
    {
        public int IdMunicipio { get; set; }
        public string Cidade { get; set; } = "";
        public string Uf { get; set; } = "";
        public int QtdPedidos { get; set; }
        public int QtdClientes { get; set; }
        public decimal TotalProdutos { get; set; }
        public decimal TotalPedido { get; set; }
        public decimal TicketMedio { get; set; }
        public decimal Percentual { get; set; }
    }

    public class PedidosPorCidadeDto
    {
        public int TotalPedidos { get; set; }
        public int TotalClientes { get; set; }
        public decimal ValorTotal { get; set; }
        public List<PedidosPorCidadeItemDto> Cidades { get; set; } = new();
    }

    public class PedidoDaCidadeDto
    {
        public int IdPedidoVenda { get; set; }
        public DateTime DataPedido { get; set; }
        public int IdCliente { get; set; }
        public string Cliente { get; set; } = "";
        public string? Documento { get; set; }
        public string Vendedor { get; set; } = "";
        public decimal TotalPedido { get; set; }
    }

    public class PedidosPorCidadeExportDto
    {
        public string Cidade { get; set; } = "";
        public string UF { get; set; } = "";
        public int QtdPedidos { get; set; }
        public int QtdClientes { get; set; }
        public decimal TotalProdutos { get; set; }
        public decimal TotalPedido { get; set; }
        public decimal TicketMedio { get; set; }
        public decimal Percentual { get; set; }
    }
}
