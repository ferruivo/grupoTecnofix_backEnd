namespace GrupoTecnofix_Api.Dtos.Dashboard
{
    public class DashboardResumoDto
    {
        public int TotalClientes { get; set; }
        public int TotalTransportadoras { get; set; }
        public int UsuariosAtivos { get; set; }
        public int PedidosVendaMes { get; set; }
        public decimal ValorVendasMes { get; set; }
        public decimal ValorVendasMesAnterior { get; set; }
        public int ItensPendentesLiberacao { get; set; }
        public int LotesAguardandoInspecao { get; set; }
        public int PedidosVendaMesAnterior { get; set; }
        public int PedidosAguardandoSeparacao { get; set; }
        public int PedidosAguardandoFaturamento { get; set; }
        public decimal ValorAguardandoFaturamento { get; set; }
        public List<DashboardVendaMesDto> VendasPorMes { get; set; } = new();
        public List<DashboardPedidoDto> UltimosPedidos { get; set; } = new();
        public List<DashboardFilaPedidoDto> AguardandoSeparacao { get; set; } = new();
        public List<DashboardFilaPedidoDto> AguardandoFaturamento { get; set; } = new();
        public List<DashboardLoteDto> LotesParaInspecao { get; set; } = new();
        public List<DashboardTopClienteDto> TopClientesMes { get; set; } = new();
        public List<DashboardAtividadeDto> AtividadeRecente { get; set; } = new();
    }

    public class DashboardAtividadeDto
    {
        public string Tipo { get; set; } = null!;
        public string Descricao { get; set; } = null!;
        public DateTime Data { get; set; }
    }

    public class DashboardVendaMesDto
    {
        public string Mes { get; set; } = null!; // yyyy-MM
        public decimal Valor { get; set; }
        public int Pedidos { get; set; }
    }

    public class DashboardPedidoDto
    {
        public int IdPedidoVenda { get; set; }
        public string Cliente { get; set; } = null!;
        public DateTime DataPedido { get; set; }
        public decimal TotalPedido { get; set; }
    }

    public class DashboardFilaPedidoDto
    {
        public int IdPedidoVenda { get; set; }
        public string Cliente { get; set; } = null!;
        public int Itens { get; set; }
        public decimal Quantidade { get; set; }
        public DateTime? Data { get; set; }
    }

    public class DashboardLoteDto
    {
        public int IdLote { get; set; }
        public string ProdutoCodigo { get; set; } = null!;
        public string ProdutoDescricao { get; set; } = null!;
        public decimal Quantidade { get; set; }
        public DateTime DataEntrada { get; set; }
        public int DiasAguardando { get; set; }
    }

    public class DashboardTopClienteDto
    {
        public string Cliente { get; set; } = null!;
        public decimal Valor { get; set; }
        public int Pedidos { get; set; }
    }
}
