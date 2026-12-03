using System.ComponentModel.DataAnnotations;

namespace GrupoTecnofix_Api.Dtos.TituloReceber
{
    /// <summary>ValorPago = dinheiro recebido; principal = ValorPago - Juros + Desconto.</summary>
    public class BaixaReceberDto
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

    public class BaixaLoteDto
    {
        [Required, MinLength(1)]
        public List<int> IdsParcela { get; set; } = new();
        public DateOnly DataPagamento { get; set; }
        [Range(1, int.MaxValue)]
        public int IdContaBancaria { get; set; }
    }

    public class EstornoDto
    {
        [Required, StringLength(255, MinimumLength = 1)]
        public string Motivo { get; set; } = "";
    }
}
