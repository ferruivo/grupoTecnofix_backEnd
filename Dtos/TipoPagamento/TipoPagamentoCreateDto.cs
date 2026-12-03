using System.ComponentModel.DataAnnotations;

namespace GrupoTecnofix_Api.Dtos.TipoPagamento
{
    public class TipoPagamentoCreateDto
    {
        [Required, StringLength(60)]
        public string Descricao { get; set; } = "";
        public bool Ativo { get; set; } = true;
    }
}
