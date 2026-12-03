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
        bool Csosn900 = false,          // Simples: CSOSN 900 com base/valor de ICMS informados
        string? CEnqIpi = null,         // cEnq do IPI quando ZeraIpi (padrão 999)
        string? Csosn = null);          // Simples: CSOSN forçado (ex.: 300 imune na exportação)

    /// <summary>
    /// Fonte: UComunicaSefaz.pas (1283-1400, 1445, 1522, 1654) + NF-e autorizadas em 2026 (Xmls/).
    /// Simples Nacional: CFOP que não é venda (CFOP.VENDA = 'N') e não é devolução sai com CSOSN 400 (sem crédito) — ver MotorTributario.
    /// </summary>
    public static class CfopRegrasTributarias
    {
        // Remessas sem incidência/suspensas: IPI com CST 50 e alíquota zero (como as NF autorizadas do legado).
        // CONFIRMAR COM O CONTADOR: suspensão do IPI (CST 55 + cEnq de suspensão) seria o enquadramento mais preciso.
        private static readonly RegraCfop RemessaIndustrializacao = new(ZeraIcms: true, CstIcms: "50", ZeraIpi: true, CstIpi: "50");
        private static readonly RegraCfop Conserto = new(ZeraIcms: true, CstIcms: "41", ZeraIpi: true, CstIpi: "50");
        // Devolução: ICMS e IPI destacados como na compra (estorno do crédito); no Simples, CSOSN 900 com base/valor.
        // (O legado "zerava" o ICMS do 5202 no regime normal, mas as NF 5202 autorizadas em 2026 destacam 18%.)
        private static readonly RegraCfop Devolucao = new(Csosn900: true);

        private static readonly IReadOnlyDictionary<string, RegraCfop> Regras =
            new Dictionary<string, RegraCfop>(StringComparer.Ordinal)
            {
                // 5949/6949: ICMS zerado com CST 90 (outras). Antes saía o CST do produto (ex.: 00) com base zero — incoerente.
                ["5949"] = new(ZeraIcms: true, CstIcms: "90"),
                ["6949"] = new(ZeraIcms: true, CstIcms: "90"),
                ["5901"] = RemessaIndustrializacao,
                ["6901"] = RemessaIndustrializacao,
                ["5915"] = Conserto,
                ["6915"] = Conserto,
                ["5916"] = Conserto,
                ["6916"] = Conserto,
                ["6923"] = new(ZeraIcms: true, CstIcms: "90", ZeraIpi: true, CstIpi: "99",
                               ZeraPisCofins: true, CstPisCofins: TributacaoDefaults.CstPisCofinsOutras),
                ["5201"] = Devolucao,
                ["6201"] = Devolucao,
                ["5202"] = Devolucao,
                ["6202"] = Devolucao,
            };

        // Exportação (7xxx), como as NF 7101 autorizadas: ICMS CST 41 (não tributada), IPI CST 53 (não tributado),
        // PIS/COFINS 99 zerados; Simples CSOSN 300 (imune). CONFIRMAR COM O CONTADOR: PIS/COFINS CST 08 (sem incidência).
        private static readonly RegraCfop Exportacao = new(ZeraIcms: true, CstIcms: "41", ZeraIpi: true, CstIpi: "53",
            ZeraPisCofins: true, CstPisCofins: TributacaoDefaults.CstPisCofinsOutras, Csosn: "300");

        private static readonly RegraCfop SemRegra = new();

        public static RegraCfop Obter(string? cfop)
        {
            var c = (cfop ?? string.Empty).Trim();
            if (Regras.TryGetValue(c, out var r)) return r;
            return c.Length == 4 && c[0] == '7' ? Exportacao : SemRegra;
        }
    }
}
