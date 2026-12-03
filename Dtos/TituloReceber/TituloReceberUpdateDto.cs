using System.ComponentModel.DataAnnotations;

namespace GrupoTecnofix_Api.Dtos.TituloReceber
{
    public class ParcelaReceberUpdateDto
    {
        public int IdParcelaReceber { get; set; }
        public DateOnly? VencimentoAcordado { get; set; }
    }

    public class TituloReceberUpdateDto
    {
        [Required, StringLength(20)]
        public string NumeroDocumento { get; set; } = "";
        [StringLength(500)]
        public string? Observacao { get; set; }
        /// <summary>Opcional: renegociacao de vencimento (so parcelas ABERTA/PARCIAL).</summary>
        public List<ParcelaReceberUpdateDto>? Parcelas { get; set; }
    }
}
