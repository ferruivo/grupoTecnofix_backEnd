namespace GrupoTecnofix_Api.Utils
{
    /// <summary>Etiqueta a imprimir (lote, produto, nº da etiqueta e quantidade).</summary>
    public record EtiquetaImpressao(string Lote, string ProdutoCodigo, string ProdutoDescricao, int Numero, int Quantidade);

    public static class EtiquetasLote
    {
        public const int FatorMaximo = 9999;

        private static int Teto(decimal v) => (int)Math.Ceiling(v);

        /// <summary>
        /// Divide a quantidade total em etiquetas de 'fator' unidades (a última com o resto).
        /// Mesma lógica histórica do recebimento. Quantidade fracionada: arredonda PARA CIMA
        /// (antes truncava silenciosamente); para quantidades inteiras o resultado é idêntico.
        /// </summary>
        public static List<int> DividirEtiquetas(decimal quantidadeTotal, int fator)
        {
            var resultado = new List<int>();
            if (quantidadeTotal <= 0 || fator <= 0) return resultado;
            fator = Math.Min(fator, FatorMaximo);

            var restante = quantidadeTotal;
            while (restante > 0)
            {
                var qtd = restante >= fator ? fator : restante;
                resultado.Add(Teto(qtd));
                restante -= qtd;
            }
            return resultado;
        }

        /// <summary>Código de barras: lote(6) + etiqueta(4) + quantidade(4).</summary>
        public static string CodigoBarras(string lote, int numero, int quantidade) =>
            lote.PadLeft(6, '0') + numero.ToString().PadLeft(4, '0') + quantidade.ToString().PadLeft(4, '0');
    }
}
