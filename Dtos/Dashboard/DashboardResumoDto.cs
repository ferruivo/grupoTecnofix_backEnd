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
        public List<DashboardAtividadeDto> AtividadeRecente { get; set; } = new();
    }

    public class DashboardAtividadeDto
    {
        public string Tipo { get; set; } = null!;
        public string Descricao { get; set; } = null!;
        public DateTime Data { get; set; }
    }
}
