using System.ComponentModel.DataAnnotations;

namespace GrupoTecnofix_Api.Dtos.TipoPagamento
{
    public class TipoPagamentoUpdateDto
    {
        public int IdTipoPagamento { get; set; }
        [Required, StringLength(60)]
        public string Descricao { get; set; } = "";
        public bool Ativo { get; set; }
    }
}
