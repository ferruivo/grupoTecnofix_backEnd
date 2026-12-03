namespace GrupoTecnofix_Api.Dtos.ContaBancaria
{
    public class ContaBancariaExcelDto
    {
        public string Descricao { get; set; } = "";
        public string Banco { get; set; } = "";
        public string Agencia { get; set; } = "";
        public string Conta { get; set; } = "";
        public string Carteira { get; set; } = "";
        public string Provedor { get; set; } = "";
        public bool Padrao { get; set; }
        public bool Ativo { get; set; }
    }
}
