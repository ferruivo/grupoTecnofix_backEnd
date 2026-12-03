using System.ComponentModel.DataAnnotations;

namespace GrupoTecnofix_Api.Dtos.TituloPagar
{
    /// <summary>ValorPago = dinheiro pago; principal = ValorPago - Juros + Desconto.</summary>
    public class BaixaPagarDto
    {
        [Range(typeof(decimal), "0.01", "9999999999999999")]
        public decimal ValorPago { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999")]
        public decimal Juros { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999")]
        public decimal Desconto { get; set; }
        public DateOnly DataPagamento { get; set; }
        [StringLength(255)]
        public string? Motivo { get; set; }
    }

    public class BaixaLotePagarDto
    {
        [Required, MinLength(1), MaxLength(500)]
        public List<int> IdsParcela { get; set; } = new();
        public DateOnly DataPagamento { get; set; }
        /// <summary>Conta de onde saiu o pagamento (opcional).</summary>
        public int? IdContaBancaria { get; set; }
    }

    public class EstornoPagarDto
    {
        [Required, StringLength(255, MinimumLength = 1)]
        public string Motivo { get; set; } = "";
    }
}
