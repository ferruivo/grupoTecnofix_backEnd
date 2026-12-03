using System.ComponentModel.DataAnnotations;

namespace GrupoTecnofix_Api.Dtos.PlanoConta
{
    public class PlanoContaCreateDto
    {
        public int? IdPai { get; set; }
        [Required, StringLength(20)]
        public string Codigo { get; set; } = "";
        [Required, StringLength(120)]
        public string Descricao { get; set; } = "";
        /// <summary>F = fixa, V = variavel, I = investimento. Filho deve igualar a natureza do pai.</summary>
        [Required, StringLength(1), RegularExpression("^[FVIfvi]$")]
        public string Natureza { get; set; } = "";
        public bool Ativo { get; set; } = true;
    }
}
