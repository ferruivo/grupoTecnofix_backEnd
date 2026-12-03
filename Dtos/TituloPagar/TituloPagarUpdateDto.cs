using System.ComponentModel.DataAnnotations;

namespace GrupoTecnofix_Api.Dtos.TituloPagar
{
    public class ParcelaPagarUpdateDto
    {
        public int IdParcelaPagar { get; set; }
        public DateOnly Vencimento { get; set; }
    }

    public class TituloPagarUpdateDto
    {
        [StringLength(30)]
        public string? NumeroDocumento { get; set; }
        [StringLength(60)]
        public string? DocPagamento { get; set; }
        [StringLength(500)]
        public string? Observacao { get; set; }
        public int? IdPlanoConta { get; set; }
        public int? IdTipoPagamento { get; set; }
        public bool ForaDoFluxo { get; set; }
        /// <summary>Opcional: altera vencimento de parcelas sem pagamento.</summary>
        public List<ParcelaPagarUpdateDto>? Parcelas { get; set; }
    }
}
