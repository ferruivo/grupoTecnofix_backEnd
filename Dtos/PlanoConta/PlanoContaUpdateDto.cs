using System.ComponentModel.DataAnnotations;

namespace GrupoTecnofix_Api.Dtos.PlanoConta
{
    /// <summary>IdPai, Nivel e Natureza sao somente leitura na edicao (hierarquia imutavel).</summary>
    public class PlanoContaUpdateDto
    {
        public int IdPlanoConta { get; set; }
        public int? IdPai { get; set; }
        [Required, StringLength(20)]
        public string Codigo { get; set; } = "";
        [Required, StringLength(120)]
        public string Descricao { get; set; } = "";
        public byte Nivel { get; set; }
        public string Natureza { get; set; } = "";
        public bool Ativo { get; set; }
    }
}
