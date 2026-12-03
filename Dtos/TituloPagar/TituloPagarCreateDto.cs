using System.ComponentModel.DataAnnotations;

namespace GrupoTecnofix_Api.Dtos.TituloPagar
{
    public class ParcelaPagarCreateDto
    {
        public DateOnly Vencimento { get; set; }
        [Range(typeof(decimal), "0.01", "9999999999999999")]
        public decimal Valor { get; set; }
    }

    /// <summary>Divide o ValorTotal em N parcelas (n-1 truncadas a 2 casas, resto na ultima).</summary>
    public class GeracaoParcelasDto
    {
        [Range(1, 60)]
        public int Quantidade { get; set; }
        public DateOnly PrimeiroVencimento { get; set; }
        [Range(1, 365)]
        public int IntervaloDias { get; set; } = 30;
    }

    /// <summary>Gera parcelas a partir da condicao de pagamento (Venc01..06), emissao = DataEmissao.</summary>
    public class CondicaoParcelasDto
    {
        [Range(1, int.MaxValue)]
        public int IdCondicaoPagamento { get; set; }
    }

    /// <summary>Informar exatamente UMA forma: Parcelas, Geracao ou Condicao.</summary>
    public class TituloPagarCreateDto
    {
        [Range(1, int.MaxValue)]
        public int IdFornecedor { get; set; }
        [Range(1, int.MaxValue)]
        public int IdEmpresa { get; set; }
        public int? IdPlanoConta { get; set; }
        public int? IdTipoPagamento { get; set; }
        [StringLength(30)]
        public string? NumeroDocumento { get; set; }
        [StringLength(60)]
        public string? DocPagamento { get; set; }
        public DateOnly DataEmissao { get; set; }
        [Range(typeof(decimal), "0.01", "9999999999999999")]
        public decimal ValorTotal { get; set; }
        public bool ForaDoFluxo { get; set; }
        [StringLength(500)]
        public string? Observacao { get; set; }

        [MaxLength(60)]
        public List<ParcelaPagarCreateDto>? Parcelas { get; set; }
        public GeracaoParcelasDto? Geracao { get; set; }
        public CondicaoParcelasDto? Condicao { get; set; }
    }
}
