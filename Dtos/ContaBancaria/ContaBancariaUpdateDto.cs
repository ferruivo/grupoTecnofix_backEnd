using System.ComponentModel.DataAnnotations;

namespace GrupoTecnofix_Api.Dtos.ContaBancaria
{
    /// <summary>ProximaSequenciaRemessa e somente leitura aqui; alterar via PUT /contas-bancarias/{id}/sequencia.</summary>
    public class ContaBancariaUpdateDto
    {
        public int IdContaBancaria { get; set; }
        [Range(1, int.MaxValue)]
        public int IdEmpresa { get; set; }
        [Required, StringLength(100)]
        public string Descricao { get; set; } = "";
        [Required, StringLength(5)]
        public string CodigoBanco { get; set; } = "";
        [Required, StringLength(10)]
        public string Agencia { get; set; } = "";
        [StringLength(2)]
        public string? AgenciaDigito { get; set; }
        [Required, StringLength(20)]
        public string Conta { get; set; } = "";
        [StringLength(2)]
        public string? ContaDigito { get; set; }
        [StringLength(10)]
        public string? Carteira { get; set; }
        [StringLength(30)]
        public string? ConvenioCedente { get; set; }
        [Required, StringLength(30)]
        public string Provedor { get; set; } = "";
        public int ProximaSequenciaRemessa { get; set; }
        public string EstrategiaNossoNumero { get; set; } = "NF_PARCELA";
        [Range(typeof(decimal), "0", "100")]
        public decimal JurosMesPercentual { get; set; }
        [Range(typeof(decimal), "0", "100")]
        public decimal MultaPercentual { get; set; }
        [Range(typeof(decimal), "0", "100")]
        public decimal DescontoPercentual { get; set; }
        [Range(0, int.MaxValue)]
        public int DiasCarencia { get; set; }
        [Range(0, int.MaxValue)]
        public int? DiasProtesto { get; set; }
        [Range(0, int.MaxValue)]
        public int? DiasBaixa { get; set; }
        [StringLength(500)]
        public string? Instrucoes { get; set; }
        public bool Padrao { get; set; }
        public bool Ativo { get; set; }
    }

    public class ContaBancariaSequenciaDto
    {
        public int ProximaSequenciaRemessa { get; set; }
    }
}
