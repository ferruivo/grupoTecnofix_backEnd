namespace GrupoTecnofix_Api.Dtos.TipoPagamento
{
    public class TipoPagamentoListDto
    {
        public int IdTipoPagamento { get; set; }
        public string Descricao { get; set; } = "";
        public bool Ativo { get; set; }
    }
}
