namespace GrupoTecnofix_Api.Dtos.TituloReceber
{
    public class TituloReceberListDto
    {
        public int IdTituloReceber { get; set; }
        public int IdCliente { get; set; }
        public string ClienteNome { get; set; } = "";
        public int IdEmpresa { get; set; }
        public long? IdNotaFiscal { get; set; }
        public string NumeroDocumento { get; set; } = "";
        public DateOnly DataEmissao { get; set; }
        public decimal ValorTotal { get; set; }
        public decimal Saldo { get; set; }
        public string Status { get; set; } = "";
    }

    public class TituloReceberDetalheDto : TituloReceberListDto
    {
        public string? Observacao { get; set; }
        public List<ParcelaReceberListDto> Parcelas { get; set; } = new();
    }

    public class ParcelaReceberListDto
    {
        public int IdParcelaReceber { get; set; }
        public int IdTituloReceber { get; set; }
        public int IdCliente { get; set; }
        public string ClienteNome { get; set; } = "";
        public string NumeroDocumento { get; set; } = "";
        public byte Numero { get; set; }
        public string Desdobramento { get; set; } = "";
        public DateOnly VencimentoOriginal { get; set; }
        public DateOnly? VencimentoAcordado { get; set; }
        public decimal ValorOriginal { get; set; }
        public decimal Saldo { get; set; }
        public string Status { get; set; } = "";
        public int? IdContaBancaria { get; set; }
        public string? NossoNumero { get; set; }
    }

    public class BaixaReceberItemDto
    {
        public int IdBaixaReceber { get; set; }
        public int IdParcelaReceber { get; set; }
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
