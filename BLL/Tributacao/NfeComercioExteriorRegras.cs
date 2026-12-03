using System.Globalization;
using GrupoTecnofix_Api.Dtos.Acbr;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Tributacao
{
    /// <summary>
    /// Grupos de comércio exterior da NF-e (funções puras), como nas NF 3102/7101 autorizadas do legado:
    /// destinatário estrangeiro (cMun 9999999, xMun EXTERIOR, UF EX, cPais/xPais, idEstrangeiro), grupo exporta,
    /// grupo DI/adi e grupo II. Validam os dados ANTES da SEFAZ.
    /// </summary>
    public static class NfeComercioExteriorRegras
    {
        public const string CodigoPaisBrasil = "1058";

        /// <summary>Destinatário no exterior: sem CNPJ/CPF/IE, não contribuinte, endereço EXTERIOR/EX e país do cadastro da nota.</summary>
        public static void AplicarDestinatarioExterior(Dest dest, NotaFiscalComercioExterior? ce)
        {
            var pais = new string((ce?.CodigoPais ?? string.Empty).Where(char.IsDigit).ToArray());
            if (pais.Length == 0 || pais.Length > 4 || string.IsNullOrWhiteSpace(ce?.NomePais))
                throw new BadRequestException("Operação com o exterior: informe o código (tabela BACEN, ex.: 1600 China) e o nome do país do destinatário.");
            if (pais.TrimStart('0') == CodigoPaisBrasil)
                throw new BadRequestException("Operação com o exterior: o país do destinatário não pode ser o Brasil (1058).");

            dest.CNPJ = null;
            dest.CPF = null;
            dest.IE = null;
            dest.ISUF = null;
            dest.indIEDest = 9;
            dest.idEstrangeiro = (ce!.IdEstrangeiro ?? string.Empty).Trim();
            dest.enderDest.cMun = "9999999";
            dest.enderDest.xMun = "EXTERIOR";
            dest.enderDest.UF = "EX";
            dest.enderDest.CEP = null;
            dest.enderDest.cPais = pais;
            dest.enderDest.xPais = ce.NomePais!.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(dest.enderDest.xLgr)) dest.enderDest.xLgr = "EXTERIOR";
            if (string.IsNullOrWhiteSpace(dest.enderDest.nro)) dest.enderDest.nro = "0";
            if (string.IsNullOrWhiteSpace(dest.enderDest.xBairro)) dest.enderDest.xBairro = "EXTERIOR";
        }

        /// <summary>Grupo exporta (obrigatório na exportação): UF e local de embarque; local de despacho opcional.</summary>
        public static Exporta MontarExporta(NotaFiscalComercioExterior? ce)
        {
            var uf = (ce?.UfEmbarque ?? string.Empty).Trim().ToUpperInvariant();
            if (uf.Length != 2 || uf == "EX" || string.IsNullOrWhiteSpace(ce?.LocalEmbarque))
                throw new BadRequestException("Exportação: informe a UF e o local de embarque (ex.: SP / Porto de Santos).");
            return new Exporta
            {
                UFSaidaPais = uf,
                xLocExporta = ce!.LocalEmbarque!.Trim(),
                xLocDespacho = string.IsNullOrWhiteSpace(ce.LocalDespacho) ? null : ce.LocalDespacho.Trim()
            };
        }

        /// <summary>Grupo DI do item: cabeçalho da DI (nota) + número da DI, adição e fabricante (planilha).</summary>
        public static DI MontarDi(int nItem, NotaFiscalItemImportacao imp, NotaFiscalComercioExterior? ce)
        {
            var pre = $"Item {nItem}: ";
            if (ce?.DataDi is not { } dDi || ce.DataDesembaraco is not { } dDesemb)
                throw new BadRequestException("Importação: informe a data de registro da DI e a data do desembaraço.");
            var ufDesemb = (ce.UfDesembaraco ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(ce.LocalDesembaraco) || ufDesemb.Length != 2)
                throw new BadRequestException("Importação: informe o local e a UF do desembaraço aduaneiro.");
            if (ce.ViaTransporte is not (>= 1 and <= 13) || ce.Intermediacao is not (>= 1 and <= 3))
                throw new BadRequestException("Importação: informe a via de transporte internacional e a forma de importação (intermediação).");

            var di = new DI
            {
                nDI = imp.NumeroDi,
                dDI = dDi,
                xLocDesemb = ce.LocalDesembaraco.Trim(),
                UFDesemb = ufDesemb,
                dDesemb = dDesemb,
                tpViaTransp = ce.ViaTransporte.Value,
                // AFRMM: obrigatório na via marítima (1).
                vAFRMM = ce.ViaTransporte == 1 ? Math.Round(imp.Afrmm, 2) : null,
                tpIntermedio = ce.Intermediacao.Value,
                cExportador = imp.CodigoFabricante,
                adi = new List<Adi> { new() { nAdicao = imp.Adicao, nSeqAdic = imp.SequencialAdicao, cFabricante = imp.CodigoFabricante } }
            };
            if (ce.Intermediacao is 2 or 3)
            {
                var cnpj = new string((ce.CnpjAdquirente ?? string.Empty).Where(char.IsLetterOrDigit).ToArray());
                var ufTerc = (ce.UfAdquirente ?? string.Empty).Trim().ToUpperInvariant();
                if (cnpj.Length != 14 || ufTerc.Length != 2)
                    throw new BadRequestException(pre + "importação por conta e ordem/encomenda exige CNPJ e UF do adquirente/encomendante.");
                di.CNPJ = cnpj;
                di.UFTerceiro = ufTerc;
            }
            return di;
        }

        /// <summary>Grupo II a partir do tributo "II" gravado (base aduaneira, valor, despesas aduaneiras na observação).</summary>
        public static II? MontarII(IEnumerable<NotaFiscalItemTributo>? tributos)
        {
            var t = tributos?.FirstOrDefault(x => string.Equals(x.TipoTributo?.Trim(), "II", StringComparison.OrdinalIgnoreCase));
            if (t is null) return null;
            var obs = NfeImpostoMapper.LerObservacao(t.Observacao);
            decimal Obs(string k) => obs.TryGetValue(k, out var v)
                && decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;
            return new II
            {
                vBC = Math.Round(t.BaseCalculo, 2),
                vDespAdu = Math.Round(Obs("vDespAdu"), 2),
                vII = Math.Round(t.Valor, 2),
                vIOF = Math.Round(Obs("vIOF"), 2)
            };
        }

        /// <summary>
        /// CST do IPI na entrada (tpNF 0): o produto guarda o CST de saída; a entrada usa o correspondente
        /// (50-55 => 00-05, 99 => 49). CST já de entrada é mantido.
        /// </summary>
        public static string CstIpiEntrada(string cst)
        {
            if (!int.TryParse(cst, out var n)) return cst;
            if (n is >= 50 and <= 55) return (n - 50).ToString("00");
            return n == 99 ? "49" : cst;
        }
    }
}
