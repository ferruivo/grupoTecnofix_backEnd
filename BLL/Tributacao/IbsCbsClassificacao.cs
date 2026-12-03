namespace GrupoTecnofix_Api.BLL.Tributacao
{
    /// <summary>
    /// CST e cClassTrib do IBS/CBS do item. Tributa = false => sem grupo de valores (gIBSCBS/gTribSN):
    /// os CST 400/410 têm ind_gIBSCBS = 0 na tabela oficial. cAtivSN: atividade do Simples (NT 2026.005).
    /// </summary>
    /// <param name="TributacaoRegular">ind_gTribRegular = 1: alíquotas zeradas no gIBSCBS e a tributação que seria devida
/// informada em gTribRegular (regras UB18-10/UB37-10/UB56-20 exceção 1, UB68-10).</param>
public sealed record ClassificacaoIbsCbs(string Cst, string CClassTrib, bool Tributa, string CAtivSN, bool TributacaoRegular = false);

    /// <summary>
    /// Fonte única CFOP -> CST/cClassTrib do IBS/CBS. Códigos da "Tabela IT 2025.002 v.1.71 - cClassTrib"
    /// (Portal da NF-e, aba Documentos > Diversos), vigente para NF-e:
    ///  - 000/000001 Situações tributadas integralmente (venda; devolução espelha a operação de origem);
    ///  - 410/410004 Exportações de bens e serviços;
    ///  - 410/410003 Doações e amostras grátis sem contraprestação;
    ///  - 410/410999 Operações não onerosas sem previsão de tributação (remessas para industrialização, conserto,
    ///    retorno e outras saídas que não são venda).
    /// CONFIRMAR COM O CONTADOR antes de produção (principalmente remessas e amostra grátis).
    ///  - 200/200022 venda de bem industrializado de fora da ZFM a contribuinte na ZFM (LC 214 art. 444);
    ///  - 200/200024 idem para contribuinte em Área de Livre Comércio (LC 214 art. 463).
    ///    Ambos com redução de 100% e tributação regular (gTribRegular); só a partir de 2027 (em 2026 o cliente
    ///    SUFRAMA segue sem IBS/CBS, como na etapa 4).
    /// </summary>
    public static class IbsCbsClassificacao
    {
        public static readonly ClassificacaoIbsCbs Tributada = new("000", "000001", true, "01");
        public static readonly ClassificacaoIbsCbs Exportacao = new("410", "410004", false, "90");
        public static readonly ClassificacaoIbsCbs AmostraGratis = new("410", "410003", false, "90");
        public static readonly ClassificacaoIbsCbs NaoOnerosa = new("410", "410999", false, "90");

        public static readonly ClassificacaoIbsCbs ZonaFranca = new("200", "200022", true, "01", true);
        public static readonly ClassificacaoIbsCbs AreaLivreComercio = new("200", "200024", true, "01", true);

        /// <summary>CST/cClassTrib da tributação regular (gTribRegular/CSTReg, cClassTribReg).</summary>
        public const string CstRegular = "000";
        public const string CClassTribRegular = "000001";

        private static readonly HashSet<string> Amostra = new() { "5911", "6911" };

        /// <summary>Municípios da ZFM (relação da regra UB66a-20 da NT 2025.002 v1.53).</summary>
        public static readonly HashSet<int> MunicipiosZfm = new() { 1301902, 1302603, 1303569 };

        /// <summary>Municípios das Áreas de Livre Comércio (relação da regra UB66a-20 da NT 2025.002 v1.53).</summary>
        public static readonly HashSet<int> MunicipiosAlc = new()
        {
            1304062, 1100106, 1400100, 1400159, 1600303, 1600600, 1200104, 1200252, 1200203
        };

        /// <summary>Área incentivada pelo município IBGE do destinatário; null fora da ZFM/ALC.</summary>
        public static ClassificacaoIbsCbs? AreaIncentivada(int? codigoMunicipioIbge)
            => codigoMunicipioIbge is not { } m ? null
                : MunicipiosZfm.Contains(m) ? ZonaFranca
                : MunicipiosAlc.Contains(m) ? AreaLivreComercio
                : null;

        /// <param name="areaIncentivada">Venda a cliente SUFRAMA em ZFM/ALC (a partir de 2027): <see cref="ZonaFranca"/>
        /// ou <see cref="AreaLivreComercio"/>; aplicada só às vendas.</param>
        public static ClassificacaoIbsCbs Obter(string? cfop, bool naturezaVenda, ClassificacaoIbsCbs? areaIncentivada = null)
        {
            var c = (cfop ?? string.Empty).Trim();
            if (c.StartsWith('7')) return Exportacao;
            if (Amostra.Contains(c)) return AmostraGratis;
            // Devolução: espelha o item da nota de origem (NT 2026.005 item 2.4); as compras/vendas de origem são
            // tributadas integralmente (000001).
            if (NfeCabecalhoRegras.EhCfopDevolucao(c)) return Tributada;
            if (!naturezaVenda) return NaoOnerosa;
            return areaIncentivada ?? Tributada;
        }
    }
}
