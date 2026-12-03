namespace GrupoTecnofix_Api.Dtos.ContaBancaria
{
    public class ContaBancariaListDto
    {
        public int IdContaBancaria { get; set; }
        public int IdEmpresa { get; set; }
        public string Descricao { get; set; } = "";
        public string CodigoBanco { get; set; } = "";
        public string Agencia { get; set; } = "";
        public string Conta { get; set; } = "";
        public string Provedor { get; set; } = "";
        public bool Padrao { get; set; }
        public bool Ativo { get; set; }
    }
}
