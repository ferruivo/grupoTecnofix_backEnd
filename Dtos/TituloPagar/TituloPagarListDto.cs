namespace GrupoTecnofix_Api.Dtos.TituloPagar
{
    public class TituloPagarFiltro
    {
        public string? Search { get; set; }
        public string? Status { get; set; }
        public int? IdFornecedor { get; set; }
        public bool? ForaDoFluxo { get; set; }
        /// <summary>Parcelas ABERTA/PARCIAL com vencimento anterior a hoje.</summary>
        public bool Vencidas { get; set; }
        /// <summary>Parcelas ABERTA/PARCIAL vencendo de hoje ate hoje + N dias.</summary>
        public int? AVencerDias { get; set; }
        public DateOnly? VencimentoDe { get; set; }
        public DateOnly? VencimentoAte { get; set; }
        /// <summary>Preenchido pelo service (data de referencia).</summary>
        public DateOnly Hoje { get; set; }
    }

    public class TituloPagarListDto
    {
        public int IdTituloPagar { get; set; }
        public int IdFornecedor { get; set; }
        public string FornecedorNome { get; set; } = "";
        public int IdEmpresa { get; set; }
        public int? IdPlanoConta { get; set; }
        public int? IdTipoPagamento { get; set; }
        public string? NumeroDocumento { get; set; }
        public string? DocPagamento { get; set; }
        public DateOnly DataEmissao { get; set; }
        public decimal ValorTotal { get; set; }
        public decimal Saldo { get; set; }
        public bool ForaDoFluxo { get; set; }
        public string Status { get; set; } = "";
    }

    public class TituloPagarDetalheDto : TituloPagarListDto
    {
        public string? Observacao { get; set; }
        public List<ParcelaPagarListDto> Parcelas { get; set; } = new();
    }

    public class ParcelaPagarListDto
    {
        public int IdParcelaPagar { get; set; }
        public int IdTituloPagar { get; set; }
        public int IdFornecedor { get; set; }
        public string FornecedorNome { get; set; } = "";
        public string? NumeroDocumento { get; set; }
        public bool ForaDoFluxo { get; set; }
        public byte Numero { get; set; }
        public DateOnly Vencimento { get; set; }
        public decimal Valor { get; set; }
        public decimal Saldo { get; set; }
        public string Status { get; set; } = "";
        public int? IdContaBancaria { get; set; }
    }

    public class BaixaPagarItemDto
    {
        public int IdBaixaPagar { get; set; }
        public int IdParcelaPagar { get; set; }
        public string Tipo { get; set; } = "";
        public decimal Valor { get; set; }
        public DateOnly DataPagamento { get; set; }
        public DateTime DataBaixa { get; set; }
        public int IdUsuario { get; set; }
        public string Origem { get; set; } = "";
        public string? Motivo { get; set; }
        public int? IdBaixaEstornada { get; set; }
    }
}
