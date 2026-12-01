namespace GrupoTecnofix_Api.Utils.Tributacao
{
    /// <summary>Validação do regime tributário no cadastro da Empresa (EMPRESA.REGIME / ALIQUOTA_REC_ICMS).</summary>
    public static class RegimeEmpresaValidator
    {
        public const string MensagemRegimeInvalido = "Regime deve ser S (Simples Nacional), P (Lucro Presumido) ou R (Lucro Real).";

        /// <summary>Normaliza (maiúsculo) e valida. Aceita S, P, R e N (legado = Presumido). Lança BadRequestException (400).</summary>
        public static string Validar(string? regime, decimal? aliquotaRecIcms)
        {
            var r = (regime ?? string.Empty).Trim().ToUpperInvariant();
            if (r is not ("S" or "P" or "R" or "N"))
                throw new BadRequestException(MensagemRegimeInvalido);

            if (r == "S")
            {
                if (aliquotaRecIcms is null)
                    throw new BadRequestException("Informe a alíquota de crédito do Simples Nacional (AliquotaRecIcms) para o regime S.");
                if (aliquotaRecIcms < 0m || aliquotaRecIcms > 100m)
                    throw new BadRequestException("Alíquota de crédito do Simples Nacional deve estar entre 0 e 100.");
            }
            return r;
        }
    }
}
