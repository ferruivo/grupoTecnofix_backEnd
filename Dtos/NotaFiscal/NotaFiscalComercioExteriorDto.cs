namespace GrupoTecnofix_Api.Dtos.NotaFiscal
{
    /// <summary>Comércio exterior da nota: país/ID estrangeiro, exportação (exporta) e cabeçalho da DI (importação).</summary>
    public class NotaFiscalComercioExteriorDto
    {
        public string? CodigoPais { get; set; }
        public string? NomePais { get; set; }
        public string? IdEstrangeiro { get; set; }
        public string? UfEmbarque { get; set; }
        public string? LocalEmbarque { get; set; }
        public string? LocalDespacho { get; set; }
        public DateOnly? DataDi { get; set; }
        public string? LocalDesembaraco { get; set; }
        public string? UfDesembaraco { get; set; }
        public DateOnly? DataDesembaraco { get; set; }
        public int? ViaTransporte { get; set; }
        public int? Intermediacao { get; set; }
        public string? CnpjAdquirente { get; set; }
        public string? UfAdquirente { get; set; }
    }

    /// <summary>Valores de importação do item (planilha do despachante). Percentuais em %.</summary>
    public class NotaFiscalItemImportacaoDto
    {
        public string NumeroDi { get; set; } = string.Empty;
        public int Adicao { get; set; }
        public int SequencialAdicao { get; set; }
        public string CodigoFabricante { get; set; } = string.Empty;
        public decimal PesoBruto { get; set; }
        public decimal PesoLiquido { get; set; }
        public decimal Vmle { get; set; }
        public decimal Frete { get; set; }
        public decimal Seguro { get; set; }
        public decimal ValorAduaneiro { get; set; }
        public decimal PercentualIi { get; set; }
        public decimal ValorIi { get; set; }
        public decimal BaseIpi { get; set; }
        public decimal PercentualIpi { get; set; }
        public decimal ValorIpi { get; set; }
        public decimal BasePisCofins { get; set; }
        public decimal PercentualPis { get; set; }
        public decimal ValorPis { get; set; }
        public decimal PercentualCofins { get; set; }
        public decimal ValorCofins { get; set; }
        public decimal TaxaSiscomex { get; set; }
        public decimal Afrmm { get; set; }
        public decimal BaseIcms { get; set; }
        public decimal PercentualIcms { get; set; }
        public decimal ValorIcms { get; set; }
    }
}
