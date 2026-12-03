using System.Text;
using GrupoTecnofix_Api.BLL.Cobranca;

namespace GrupoTecnofix_Api.Tests.Cobranca;

/// <summary>
/// Monta arquivos de retorno Itau CNAB 400 SINTETICOS escrevendo cada campo nas posicoes documentadas
/// (mesma tabela de Cnab400ItauRetornoLayout, repetida aqui de proposito: o teste nao usa as constantes de producao).
/// Layout NAO validado contra arquivo real do banco.
/// </summary>
public static class RetornoArquivoBuilder
{
    public static string Linha(params (int pos, string valor)[] campos)
    {
        var buf = new char[400];
        Array.Fill(buf, ' ');
        foreach (var (pos, valor) in campos)
            for (var i = 0; i < valor.Length; i++) buf[pos - 1 + i] = valor[i];
        return new string(buf);
    }

    public static string Header(string banco = "341") => Linha((1, "02RETORNO01COBRANCA"), (77, banco), (80, "BANCO ITAU SA"), (95, "011226"), (395, "000001"));
    public static string Trailer(int seq) => Linha((1, "9"), (395, seq.ToString("D6")));

    public static string Centavos(decimal v) => ((long)Math.Round(v * 100m)).ToString("D13");
    public static string Data(DateOnly d) => d.ToString("ddMMyy");

    public static string Detalhe(string nosso, string ocorrencia = "06", DateOnly? dataOcorrencia = null, DateOnly? credito = null,
        decimal pago = 0m, decimal juros = 0m, decimal desconto = 0m, string seuNumero = "12345", string? erros = null,
        DateOnly? vencimento = null, decimal valorTitulo = 0m, int seq = 2)
        => Linha(
            (1, "1"), (2, "02"),
            (38, nosso),                                   // uso da empresa (eco do 38-44 da remessa)
            (63, "00000000"),                              // nosso numero banco (remessa enviou zeros)
            (86, "00012345"),                              // nosso numero banco 8 digitos
            (108, "I"), (109, ocorrencia),
            (111, Data(dataOcorrencia ?? new DateOnly(2026, 11, 30))),
            (117, seuNumero.PadRight(10)),
            (147, Data(vencimento ?? new DateOnly(2026, 12, 5))),
            (153, Centavos(valorTitulo)),
            (241, Centavos(desconto)),
            (254, Centavos(pago)),
            (267, Centavos(juros)),
            (296, Data(credito ?? new DateOnly(2026, 12, 1))),
            (378, erros ?? ""),
            (395, seq.ToString("D6")));

    public static byte[] Arquivo(IEnumerable<string> detalhes, string? header = null, bool comTrailer = true, string nl = "\r\n", bool nlFinal = true)
    {
        var linhas = new List<string> { header ?? Header() };
        linhas.AddRange(detalhes);
        if (comTrailer) linhas.Add(Trailer(linhas.Count + 1));
        var s = string.Join(nl, linhas) + (nlFinal ? nl : "");
        return Cnab400Itau.Windows1252.GetBytes(s);
    }

    public static Stream Stream(byte[] b) => new MemoryStream(b);
}
