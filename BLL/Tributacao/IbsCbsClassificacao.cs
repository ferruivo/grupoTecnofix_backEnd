namespace GrupoTecnofix_Api.BLL.Tributacao
{
    /// <summary>
    /// CST e cClassTrib do IBS/CBS do item. Tributa = false => sem grupo de valores (gIBSCBS/gTribSN):
    /// os CST 400/410 têm ind_gIBSCBS = 0 na tabela oficial. cAtivSN: atividade do Simples (NT 2026.005).
    /// </summary>
    public sealed record ClassificacaoIbsCbs(string Cst, string CClassTrib, bool Tributa, string CAtivSN);

    /// <summary>
    /// Fonte única CFOP -> CST/cClassTrib do IBS/CBS. Códigos da "Tabela IT 2025.002 v.1.71 - cClassTrib"
    /// (Portal da NF-e, aba Documentos > Diversos), vigente para NF-e:
    ///  - 000/000001 Situações tributadas integralmente (venda; devolução espelha a operação de origem);
    ///  - 410/410004 Exportações de bens e serviços;
    ///  - 410/410003 Doações e amostras grátis sem contraprestação;
    ///  - 410/410999 Operações não onerosas sem previsão de tributação (remessas para industrialização, conserto,
    ///    retorno e outras saídas que não são venda).
    /// CONFIRMAR COM O CONTADOR antes de produção (principalmente remessas e amostra grátis).
    /// SUFRAMA/ZFM (CST 200/200022 com tributação regular) não é tratada: o motor não gera IBS/CBS nesse caso.
    /// </summary>
    public static class IbsCbsClassificacao
    {
        public static readonly ClassificacaoIbsCbs Tributada = new("000", "000001", true, "01");
        public static readonly ClassificacaoIbsCbs Exportacao = new("410", "410004", false, "90");
        public static readonly ClassificacaoIbsCbs AmostraGratis = new("410", "410003", false, "90");
        public static readonly ClassificacaoIbsCbs NaoOnerosa = new("410", "410999", false, "90");

        private static readonly HashSet<string> Amostra = new() { "5911", "6911" };

        public static ClassificacaoIbsCbs Obter(string? cfop, bool naturezaVenda)
        {
            var c = (cfop ?? string.Empty).Trim();
            if (c.StartsWith('7')) return Exportacao;
            if (Amostra.Contains(c)) return AmostraGratis;
            // Devolução: espelha o item da nota de origem (NT 2026.005 item 2.4); as compras/vendas de origem são
            // tributadas integralmente (000001).
            if (NfeCabecalhoRegras.EhCfopDevolucao(c)) return Tributada;
            return naturezaVenda ? Tributada : NaoOnerosa;
        }
    }
}
