using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Tributacao
{
    /// <summary>
    /// Regras do cabeçalho da NF-e derivadas do cadastro da empresa e dos CFOPs dos itens (funções puras).
    /// Validam a coerência ANTES da SEFAZ para evitar rejeições previsíveis.
    /// </summary>
    public static class NfeCabecalhoRegras
    {
        /// <summary>
        /// CRT a partir de EMPRESA.REGIME: 'S' Simples = 1; 'P' Presumido, 'R' Real e 'N' (legado) = 3 (regime normal).
        /// </summary>
        public static int Crt(string? regimeEmpresa)
        {
            switch ((regimeEmpresa ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "S": return 1;
                case "P":
                case "R":
                case "N": return 3;
                default:
                    throw new BadRequestException($"Regime tributário da empresa ('{regimeEmpresa}') inválido: ajuste o cadastro da empresa (S, P ou R).");
            }
        }

        /// <summary>
        /// tpNF e idDest a partir do 1º dígito do CFOP de todos os itens, conferindo a UF do destinatário.
        /// 1/5 = interna (1); 2/6 = interestadual (2); 3/7 = exterior (3). 1/2/3 = entrada (tpNF 0); 5/6/7 = saída (tpNF 1).
        /// </summary>
        public static (int TpNF, int IdDest) TipoEDestino(IEnumerable<string?> cfops, string? ufEmitente, string? ufDestinatario)
        {
            var lista = cfops.Select(c => (c ?? string.Empty).Trim()).ToList();
            if (lista.Count == 0)
                throw new BadRequestException("A nota não tem itens.");
            if (lista.Any(c => c.Length != 4 || !c.All(char.IsDigit)))
                throw new BadRequestException("Há item com CFOP inválido (deve ter 4 dígitos).");

            var digitos = lista.Select(c => c[0]).Distinct().ToList();
            if (digitos.Count > 1)
                throw new BadRequestException(
                    $"Os itens misturam CFOPs de grupos diferentes ({string.Join(", ", lista.Distinct())}): todos devem ser internos, interestaduais ou do exterior, e todos de entrada ou de saída.");

            var tpNF = digitos[0] switch
            {
                '1' or '2' or '3' => 0,
                '5' or '6' or '7' => 1,
                _ => throw new BadRequestException($"CFOP {lista[0]} não é de entrada nem de saída de mercadoria.")
            };
            var idDest = digitos[0] switch
            {
                '1' or '5' => 1,
                '2' or '6' => 2,
                _ => 3
            };

            if (idDest == 3)
                throw new BadRequestException("Operações com o exterior (CFOP 3xxx/7xxx: importação e exportação) ainda não são suportadas na emissão.");

            var ufEmit = (ufEmitente ?? string.Empty).Trim().ToUpperInvariant();
            var ufDest = (ufDestinatario ?? string.Empty).Trim().ToUpperInvariant();
            if (ufEmit.Length > 0 && ufDest.Length > 0)
            {
                if (idDest == 1 && ufDest != ufEmit)
                    throw new BadRequestException(
                        $"CFOP {lista[0]} é de operação interna, mas o destinatário está em {ufDest} (emitente em {ufEmit}): use o CFOP interestadual correspondente.");
                if (idDest == 2 && ufDest == ufEmit)
                    throw new BadRequestException(
                        $"CFOP {lista[0]} é de operação interestadual, mas o destinatário está na mesma UF do emitente ({ufEmit}): use o CFOP interno correspondente.");
            }

            return (tpNF, idDest);
        }

        /// <summary>CFOPs de venda/transferência como contribuinte SUBSTITUTO (ICMS-ST retido na nota: CST 10).</summary>
        private static readonly HashSet<string> CfopsSubstituto = new()
        {
            "5401", "5402", "5403", "5408", "5409",
            "6401", "6402", "6403", "6404", "6408", "6409"
        };

        /// <summary>
        /// Coerência CFOP x ST: ST retido (CST 10) exige CFOP de substituto (5401/5403/6401/6403...); e esses CFOPs
        /// exigem ST calculado. Evita NF como as do legado (5401 sem ST, 6101 com ST).
        /// </summary>
        public static void ValidarCfopSt(int nItem, string? cfop, bool temSt)
        {
            var c = (cfop ?? string.Empty).Trim();
            var substituto = CfopsSubstituto.Contains(c);
            if (temSt && !substituto)
                throw new BadRequestException(
                    $"Item {nItem}: ICMS-ST calculado com CFOP {c}. Para reter ST use o CFOP de substituto (ex.: 5401/6401 produção, 5403/6403 revenda).");
            if (!temSt && substituto)
                throw new BadRequestException(
                    $"Item {nItem}: CFOP {c} é de venda com ST retido, mas o ICMS-ST não foi calculado (cliente sujeito a ST e MVA da UF/NCM cadastrados?).");
        }

        /// <summary>
        /// indIEDest pelo cadastro: IE com dígitos = contribuinte (1, envia a IE); "ISENTO" = 2; sem IE = não contribuinte (9).
        /// Pessoa física (CPF) é sempre 9. Fonte única para o motor (DIFAL) e para a emissão.
        /// </summary>
        public static int IndIeDest(bool pessoaFisica, string? inscricaoEstadual, out string? ieEnvio)
        {
            ieEnvio = null;
            if (pessoaFisica) return 9;
            var ie = (inscricaoEstadual ?? string.Empty).Trim();
            if (ie.Equals("ISENTO", StringComparison.OrdinalIgnoreCase)) return 2;
            var digitos = new string(ie.Where(char.IsDigit).ToArray());
            if (digitos.Length == 0) return 9;
            ieEnvio = digitos;
            return 1;
        }

        /// <summary>modFrete: códigos 0-4/9 da NF-e; aceita também o legado 'CIF' (0) e 'FOB' (1). Vazio = 9 (sem frete).</summary>
        public static int ModalidadeFrete(string? tipoFrete)
        {
            var t = (tipoFrete ?? string.Empty).Trim().ToUpperInvariant();
            return t switch
            {
                "" => 9,
                "CIF" => 0,
                "FOB" => 1,
                "0" or "1" or "2" or "3" or "4" or "9" => int.Parse(t),
                _ => throw new BadRequestException($"Tipo de frete '{tipoFrete}' inválido (use 0, 1, 2, 3, 4 ou 9).")
            };
        }

        /// <summary>
        /// Texto obrigatório do Simples Nacional nas informações complementares (LC 123/06 art. 23; Res. CGSN 140 art. 59),
        /// com o crédito de ICMS quando há CSOSN 101.
        /// </summary>
        public static string? TextoSimples(bool simples, decimal aliquotaCredito, decimal valorCredito)
        {
            if (!simples) return null;
            var pt = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
            var txt = "DOCUMENTO EMITIDO POR ME OU EPP OPTANTE PELO SIMPLES NACIONAL. NAO GERA DIREITO A CREDITO FISCAL DE IPI.";
            if (valorCredito > 0m)
                txt += $" PERMITE O APROVEITAMENTO DO CREDITO DE ICMS NO VALOR DE R$ {valorCredito.ToString("N2", pt)}, CORRESPONDENTE A ALIQUOTA DE {aliquotaCredito.ToString("0.00", pt)}%, NOS TERMOS DO ART. 23 DA LC 123/2006.";
            return txt;
        }

        /// <summary>infCpl: texto do Simples + observações da nota, separados por " | "; limitado a 5000 caracteres (leiaute).</summary>
        public static string? InformacoesComplementares(params string?[] partes)
        {
            var txt = string.Join(" | ", partes.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()));
            if (txt.Length == 0) return null;
            return txt.Length <= 5000 ? txt : txt[..5000];
        }
    }
}
