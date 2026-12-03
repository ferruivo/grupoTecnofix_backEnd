using System.ComponentModel.DataAnnotations;

namespace GrupoTecnofix_Api.Dtos.ClienteDiaPagamento
{
    /// <summary>DiaSemana: 1=domingo ... 7=sabado (Delphi, igual ao legado).</summary>
    public class ClienteDiaPagamentoDto
    {
        public int IdCliente { get; set; }
        public int DiaSemana { get; set; }
    }

    public class ClienteDiaPagamentoUpdateDto
    {
        [Range(1, 7, ErrorMessage = "Dia da semana deve estar entre 1 (domingo) e 7 (sábado).")]
        public int DiaSemana { get; set; }
    }
}
