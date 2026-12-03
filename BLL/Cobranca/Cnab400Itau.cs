using System.Globalization;
using System.Text;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Cobranca
{
    /// <summary>
    /// CNAB 400 Itaú (remessa). Reproduz URemessaBanco.pas GeraRemessaItau (header, detalhe, trailer; 400 colunas, CRLF por linha).
    /// Nome do arquivo = CB + ddMMyy + .txt (igual ao arquivo real do legado; remessas no mesmo dia repetem o nome).
    /// Juros por dia: legado = valor x 0.00166666 (constante fixa). Regra aqui: conta.JurosMesPercentual == 0 => constante do legado
    /// (saída idêntica ao legado sem configurar nada); > 0 => valor x (juros/100/30), arredondado em centavos.
    /// Multa/desconto/IOF/abatimento = 0 como no legado (conta.MultaPercentual/DescontoPercentual NAO são gravados:
    /// o legado não tem campo claro para eles).
    /// Texto: MAIUSCULAS e Windows-1252 (1 byte por caractere, como o arquivo real do legado); caracteres fora da 1252 e controles viram espaco. Partes fixas/numericas: ASCII.
    /// </summary>
    public partial class Cnab400Itau : IProvedorCobranca
    {
        public const string CodigoProvedor = ProvedoresCobranca.Cnab400Itau;
        private const decimal PercJurosDiaLegado = 0.00166666m;
        private const string OcorrenciaRemessa = "01";

        public string Codigo => CodigoProvedor;
        public ProvedorCapacidades Capacidades => ProvedorCapacidades.RemessaArquivo | ProvedorCapacidades.RetornoArquivo;

        public ArquivoRemessa GerarRemessa(ContextoRemessa ctx, IReadOnlyList<ParcelaParaRemessa> parcelas)
        {
            if (parcelas == null || parcelas.Count == 0)
                throw new BadRequestException("Nenhuma parcela para a remessa.");

            var conta = ctx.Conta;
            var agencia = Num(conta.Agencia, 4, "agência");
            var cc = Num(conta.Conta, 5, "conta");
            var dac = Sanitizar(conta.ContaDigito).Trim();
            if (dac.Length != 1) throw new ConflictException("Dígito da conta (DAC) deve ter 1 caractere.");
            var carteira = Num(conta.Carteira, 3, "carteira");
            var cnpj = Num(ctx.Cnpj, 14, "CNPJ da empresa", exato: true);
            var data = ctx.GeradoEm.ToString("ddMMyy", CultureInfo.InvariantCulture);

            var linhas = new List<string>();
            var itens = new List<RemessaItemInfo>();
            var reg = 1;

            // HEADER
            var h = new StringBuilder();
            h.Append("01REMESSA01COBRANCA       ");                 // 1-26
            h.Append(agencia).Append("00").Append(cc).Append(dac);  // 27-38
            h.Append(' ', 8);                                       // 39-46
            var nomeEmp = Sanitizar(ctx.RazaoSocial).Trim();
            if (nomeEmp.Length > 30) nomeEmp = nomeEmp[..30];
            h.Append(nomeEmp.PadLeft(30));                          // 47-76 (Format %30s: alinhado à direita)
            h.Append("341BANCO ITAU SA  ");                         // 77-94
            h.Append(data);                                         // 95-100
            h.Append(' ', 294);                                     // 101-394
            h.Append(reg.ToString("D6"));                           // 395-400
            linhas.Add(Validar(h));
            reg++;

            foreach (var p in parcelas)
            {
                // Documento (111-120) tem 10 posições; a largura de 6 dígitos da NF só vale para o nosso número NF_PARCELA (NossoNumeroBuilder).
                if (p.NumeroNota < 1 || p.NumeroNota > 9_999_999_999)
                    throw new ConflictException($"Número do documento {p.NumeroNota} não cabe no layout.");
                var nosso = p.NossoNumeroPreDefinido ?? NossoNumeroBuilder.Montar("NF_PARCELA", p.NumeroNota, p.Desdobramento - 64, null);
                if (nosso.Length != NossoNumeroBuilder.Largura || !nosso.All(char.IsAsciiDigit))
                    throw new ConflictException($"Nosso número '{nosso}' inválido para o layout (7 dígitos).");

                var valorCent = Cent(p.Valor * 100m, "valor");
                var perc = conta.JurosMesPercentual > 0 ? conta.JurosMesPercentual / 100m / 30m : PercJurosDiaLegado;
                var jurosCent = Cent(p.Valor * perc * 100m, "juros");

                var d = new StringBuilder();
                d.Append('1').Append("02");                                   // 1-3
                d.Append(cnpj);                                               // 4-17
                d.Append(agencia).Append("00").Append(cc).Append(dac);        // 18-29
                d.Append("    ").Append("0000");                              // 30-37
                d.Append(nosso);                                              // 38-44 (NF 6 + parcela 1)
                d.Append(' ', 18);                                            // 45-62
                d.Append("00000000").Append("0000000000000");                 // 63-83
                d.Append(carteira);                                           // 84-86
                d.Append(' ', 21);                                            // 87-107
                d.Append('I').Append(OcorrenciaRemessa);                      // 108-110
                d.Append(p.NumeroNota.ToString(CultureInfo.InvariantCulture).PadRight(10)); // 111-120
                d.Append(Dt(p.Vencimento));                                   // 121-126
                d.Append(valorCent);                                          // 127-139
                d.Append("341").Append("00000").Append("01").Append('N');     // 140-150
                d.Append(Dt(p.Emissao));                                      // 151-156
                d.Append("43").Append("00");                                  // 157-160
                d.Append(jurosCent);                                          // 161-173
                d.Append("000000");                                           // 174-179 data limite desconto
                d.Append("0000000000000").Append("0000000000000").Append("0000000000000"); // 180-218 desconto, IOF, abatimento
                var s = p.Sacado;
                var cpf = Digits(s.Cpf);
                if (cpf.Length > 0)
                    d.Append("01").Append(Num(cpf, 11, "CPF do sacado")).Append("   "); // 219-234
                else
                    d.Append("02").Append(Num(s.Cnpj, 14, "CNPJ do sacado"));
                d.Append(Txt(s.Nome, 30));                                    // 235-264
                d.Append(' ', 10);                                            // 265-274
                d.Append(Txt(s.Endereco, 40));                                // 275-314
                d.Append(Txt(s.Bairro, 12));                                  // 315-326
                d.Append(Txt(Digits(s.Cep), 8));                              // 327-334
                d.Append(Txt(s.Cidade, 15));                                  // 335-349
                d.Append(Txt(s.Uf, 2));                                       // 350-351
                d.Append(' ', 30).Append("   ").Append("000000").Append("00").Append("  "); // 352-394
                d.Append(reg.ToString("D6"));                                 // 395-400
                linhas.Add(Validar(d));
                reg++;
                itens.Add(new RemessaItemInfo(p.IdParcelaReceber, nosso, OcorrenciaRemessa));
            }

            var t = new StringBuilder("9");
            t.Append(' ', 393).Append(reg.ToString("D6"));
            linhas.Add(Validar(t));

            var sb = new StringBuilder();
            foreach (var l in linhas) sb.Append(l).Append("\r\n");
            return new ArquivoRemessa("CB" + data + ".txt", Windows1252.GetBytes(sb.ToString()), itens);
        }

        // ---- helpers ----
        private static string Validar(StringBuilder sb)
        {
            if (sb.Length != 400) throw new InvalidOperationException($"Linha CNAB com {sb.Length} colunas (esperado 400).");
            return sb.ToString();
        }

        private static string Dt(DateOnly d) => d.ToString("ddMMyy", CultureInfo.InvariantCulture);

        private static string Cent(decimal valor, string campo)
        {
            var c = Math.Round(valor, 0, MidpointRounding.AwayFromZero);
            if (c < 0 || c > 9_999_999_999_999m) throw new ConflictException($"Valor de {campo} fora do limite do layout.");
            return ((long)c).ToString("D13", CultureInfo.InvariantCulture);
        }

        private static string Digits(string? s) => new((s ?? "").Where(char.IsAsciiDigit).ToArray());

        private static string Num(string? s, int largura, string campo, bool exato = false)
        {
            var d = Digits(s);
            if (d.Length == 0 || d.Length > largura || (exato && d.Length != largura))
                throw new ConflictException($"Campo {campo} inválido para o layout ({largura} dígitos).");
            return d.PadLeft(largura, '0');
        }

        /// <summary>Texto em maiusculas/1252; truncado em caracteres (1252 = 1 byte/char) e completado com espacos a direita.</summary>
        private static string Txt(string? s, int largura)
        {
            var a = Sanitizar(s);
            return a.Length > largura ? a[..largura] : a.PadRight(largura);
        }

        public static readonly Encoding Windows1252 = CriarWindows1252();

        private static Encoding CriarWindows1252()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance); // idempotente
            return Encoding.GetEncoding(1252, EncoderFallback.ReplacementFallback, DecoderFallback.ReplacementFallback);
        }

        // Caracteres imprimiveis representaveis na 1252 (bytes 0x20-0xFF, exceto controles/indefinidos).
        private static readonly HashSet<char> Permitidos = CriarPermitidos();

        private static HashSet<char> CriarPermitidos()
        {
            var set = new HashSet<char>();
            for (var b = 0x20; b <= 0xFF; b++)
            {
                if (b >= 0x7F && b <= 0x9F && (b == 0x7F || b == 0x81 || b == 0x8D || b == 0x8F || b == 0x90 || b == 0x9D)) continue;
                var c = Windows1252.GetString(new[] { (byte)b })[0];
                if (!char.IsControl(c)) set.Add(c);
            }
            return set;
        }

        /// <summary>
        /// Texto do sacado/empresa: NFC, maiusculas, mantem so o que existe na Windows-1252; o resto
        /// (controles, fora da 1252, surrogates soltos) vira espaco. Sempre 1 char = 1 byte.
        /// </summary>
        public static string Sanitizar(string? s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var limpo = new StringBuilder(s.Length);
            for (var i = 0; i < s.Length; i++) // surrogates (validos ou soltos) -> espaco; evita excecao no Normalize
                limpo.Append(char.IsSurrogate(s[i]) ? ' ' : s[i]);
            var sb = new StringBuilder(s.Length);
            foreach (var ch in limpo.ToString().Normalize(NormalizationForm.FormC).ToUpperInvariant())
                sb.Append(Permitidos.Contains(ch) ? ch : ' ');
            return sb.ToString();
        }
    }
}
