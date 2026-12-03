namespace GrupoTecnofix_Api.Utils.Tributacao
{
    /// <summary>Regra tributária especial de um CFOP (fonte única; não espalhar if por CFOP).</summary>
    public sealed record RegraCfop(
        bool ZeraIcms = false,          // regime normal: base e valor de ICMS = 0
        string? CstIcms = null,         // CST de ICMS forçado
        bool ZeraIpi = false,           // IPI zerado
        string? CstIpi = null,          // CST de IPI forçado (quando ZeraIpi)
        bool ZeraPisCofins = false,     // PIS/COFINS zerados
        string? CstPisCofins = null,    // CST forçado de PIS/COFINS (quando ZeraPisCofins)
        bool Csosn900 = false);         // Simples: CSOSN 900 com base/valor de ICMS informados

    /// <summary>Fonte: UComunicaSefaz.pas (1283-1400, 1445, 1522, 1654).</summary>
    public static class CfopRegrasTributarias
    {
        private static readonly IReadOnlyDictionary<string, RegraCfop> Regras =
            new Dictionary<string, RegraCfop>(StringComparer.Ordinal)
            {
                // 5949/6949: ICMS zerado com CST 90 (outras). Antes saía o CST do produto (ex.: 00) com base zero — incoerente.
                ["5949"] = new(ZeraIcms: true, CstIcms: "90"),
                ["6949"] = new(ZeraIcms: true, CstIcms: "90"),
                ["5901"] = new(ZeraIcms: true, CstIcms: "50"),
                ["6923"] = new(ZeraIcms: true, CstIcms: "90", ZeraIpi: true, CstIpi: "99",
                               ZeraPisCofins: true, CstPisCofins: TributacaoDefaults.CstPisCofinsOutras),
                // Devolução: Delphi zera ICMS (normal) só no 5202; no Simples, 5202/6202 => CSOSN 900.
                ["5202"] = new(ZeraIcms: true, Csosn900: true),
                ["6202"] = new(Csosn900: true),
            };

        private static readonly RegraCfop SemRegra = new();

        public static RegraCfop Obter(string? cfop)
            => cfop != null && Regras.TryGetValue(cfop.Trim(), out var r) ? r : SemRegra;
    }
}
