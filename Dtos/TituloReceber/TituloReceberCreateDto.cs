using System.ComponentModel.DataAnnotations;

namespace GrupoTecnofix_Api.Dtos.TituloReceber
{
    public class ParcelaReceberCreateDto
    {
        public DateOnly Vencimento { get; set; }
        [Range(typeof(decimal), "0.01", "9999999999999999")]
        public decimal Valor { get; set; }
    }

    public class TituloReceberCreateDto
    {
        [Range(1, int.MaxValue)]
        public int IdCliente { get; set; }
        [Range(1, int.MaxValue)]
        public int IdEmpresa { get; set; }
        [Required, StringLength(20)]
        public string NumeroDocumento { get; set; } = "";
        public DateOnly DataEmissao { get; set; }
        [StringLength(500)]
        public string? Observacao { get; set; }
        [Required, MinLength(1), MaxLength(6)]
        public List<ParcelaReceberCreateDto> Parcelas { get; set; } = new();
    }
}
