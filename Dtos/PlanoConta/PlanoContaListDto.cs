namespace GrupoTecnofix_Api.Dtos.PlanoConta
{
    public class PlanoContaListDto
    {
        public int IdPlanoConta { get; set; }
        public int? IdPai { get; set; }
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        public byte Nivel { get; set; }
        public string Natureza { get; set; } = "";
        public bool Ativo { get; set; }
    }
}
