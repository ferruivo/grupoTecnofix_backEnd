using System.Text;
using GrupoTecnofix_Api.BLL.Cobranca;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Cobranca;

public class Cnab400ItauRemessaTests
{
    // juros = 0 => padrao do legado (constante 0.00166666 por dia). > 0 => sobrescreve (valor x juros/100/30).
    private static ContaBancarium Conta(decimal juros = 0m) => new()
    {
        IdContaBancaria = 1, IdEmpresa = 1, Descricao = "Itau", CodigoBanco = "341", Agencia = "0123", Conta = "45678",
        ContaDigito = "9", Carteira = "109", Provedor = "CNAB400_ITAU", EstrategiaNossoNumero = "NF_PARCELA",
        JurosMesPercentual = juros
    };

    private static ContextoRemessa Ctx(decimal juros = 0m, int seq = 1) => new()
    {
        Conta = Conta(juros), RazaoSocial = "TECNOFIX COMERCIO LTDA", Cnpj = "12.345.678/0001-95",
        Sequencial = seq, GeradoEm = new DateTime(2026, 12, 2, 10, 0, 0)
    };

    private static SacadoRemessa Sacado(string nome = "Joao da Silva Ltda") => new(nome, null, "98765432000110",
        "Rua das Flores 100", "Centro", "69000000", "Manaus", "AM");

    private static ParcelaParaRemessa Parcela(int id, long nf, int parcela, decimal valor = 100m, SacadoRemessa? s = null)
        => new(id, nf, parcela, (char)(64 + parcela), new DateOnly(2026, 11, 20), new DateOnly(2027, 1, 4), valor, s ?? Sacado(), null);

    private static string[] Linhas(ArquivoRemessa a)
    {
        var txt = Cnab400Itau.Windows1252.GetString(a.Conteudo);
        Assert.EndsWith("\r\n", txt);
        return txt[..^2].Split("\r\n");
    }

    private static readonly Cnab400Itau Itau = new();

    // GOLDEN: derivado a mao do legado URemessaBanco.pas GeraRemessaItau (Writeln do detalhe, ~linhas 214-282).
    // Entrada: NF 12345, desdobramento B (Ord('B')-64 = 2), valor_devido 100,00, vencimento_inicial 04/01/2027,
    // emissao 20/11/2026, conta ag 0123 / cc 45678-9, carteira 109, cnpj cedente 12345678000195,
    // sacado CNPJ 98765432000110 (cpf vazio => tipo '02'). Conta com juros 0 = padrao legado (perc fixo 0.00166666).
    // Passos: pos 38-43 = FormatFloat('000000',12345) = "012345"; pos 44 = IntToStr(2) = "2"; pos 84-86 = FormatFloat('000',109) = "109";
    // pos 111-120 = Format('%-10s','12345') = "12345     "; pos 121-126 = "040127"; pos 127-139 = 100,00*100 = "0000000010000";
    // pos 151-156 = "201126"; pos 161-173 = 100*0.00166666*100 = 16.6666 -> 17 -> "0000000000017"; pos 219-220 = "02".
    [Fact]
    public void Detalhe_golden_NF12345_parcelaB()
    {
        var arq = Itau.GerarRemessa(Ctx(), new[] { Parcela(10, 12345, 2) });
        var l = Linhas(arq);
        Assert.Equal(3, l.Length);
        var d = l[1];
        Assert.Equal(400, d.Length);
        Assert.Equal("1", d[0..1]);
        Assert.Equal("02", d[1..3]);
        Assert.Equal("12345678000195", d[3..17]);
        Assert.Equal("0123", d[17..21]);
        Assert.Equal("00", d[21..23]);
        Assert.Equal("45678", d[23..28]);
        Assert.Equal("9", d[28..29]);
        Assert.Equal("    0000", d[29..37]);
        Assert.Equal("0123452", d[37..44]);
        Assert.Equal(new string(' ', 18), d[44..62]);
        Assert.Equal("00000000" + "0000000000000", d[62..83]);
        Assert.Equal("109", d[83..86]);
        Assert.Equal(new string(' ', 21), d[86..107]);
        Assert.Equal("I01", d[107..110]);
        Assert.Equal("12345     ", d[110..120]);
        Assert.Equal("040127", d[120..126]);
        Assert.Equal("0000000010000", d[126..139]);
        Assert.Equal("341" + "00000" + "01" + "N", d[139..150]);
        Assert.Equal("201126", d[150..156]);
        Assert.Equal("4300", d[156..160]);
        Assert.Equal("0000000000017", d[160..173]);
        Assert.Equal(new string('0', 6 + 39), d[173..218]);
        Assert.Equal("02", d[218..220]);
        Assert.Equal("98765432000110", d[220..234]);
        Assert.Equal("JOAO DA SILVA LTDA".PadRight(30), d[234..264]);
        Assert.Equal(new string(' ', 10), d[264..274]);
        Assert.Equal("RUA DAS FLORES 100".PadRight(40), d[274..314]);
        Assert.Equal("CENTRO".PadRight(12), d[314..326]);
        Assert.Equal("69000000", d[326..334]);
        Assert.Equal("MANAUS".PadRight(15), d[334..349]);
        Assert.Equal("AM", d[349..351]);
        Assert.Equal(new string(' ', 33) + "000000" + "00" + "  ", d[351..394]);
        Assert.Equal("000002", d[394..400]);
        Assert.Equal("0123452", arq.Itens[0].NossoNumero);
        Assert.Equal("01", arq.Itens[0].Ocorrencia);
        Assert.Equal(10, arq.Itens[0].IdParcelaReceber);
    }

    [Fact]
    public void Pessoa_fisica_usa_tipo01_cpf_mais_3_espacos()
    {
        var s = new SacadoRemessa("Maria", "12345678901", null, "Rua A 1", "B", "69000000", "Manaus", "AM");
        var d = Linhas(Itau.GerarRemessa(Ctx(), new[] { Parcela(1, 1, 1, 10m, s) }))[1];
        Assert.Equal("01" + "12345678901" + "   ", d[218..234]);
    }

    [Fact]
    public void Header_e_trailer_tem_400_colunas_e_numeracao_de_registro()
    {
        var arq = Itau.GerarRemessa(Ctx(), new[] { Parcela(1, 100, 1), Parcela(2, 100, 2), Parcela(3, 200, 1) });
        var l = Linhas(arq);
        Assert.Equal(5, l.Length);
        Assert.All(l, x => Assert.Equal(400, x.Length));
        var h = l[0];
        Assert.Equal("01REMESSA01COBRANCA       ", h[0..26]);
        Assert.Equal("0123" + "00" + "45678" + "9", h[26..38]);
        Assert.Equal(new string(' ', 8), h[38..46]);
        Assert.Equal("TECNOFIX COMERCIO LTDA".PadLeft(30), h[46..76]);
        Assert.Equal("341BANCO ITAU SA  021226", h[76..100]);
        Assert.Equal(new string(' ', 294), h[100..394]);
        Assert.Equal("000001", h[394..400]);
        Assert.Equal(new[] { "000002", "000003", "000004" }, l[1..4].Select(x => x[394..400]));
        Assert.Equal("9" + new string(' ', 393) + "000005", l[4]);
        Assert.Equal("CB021226.txt", arq.NomeArquivo);
        Assert.Equal(5 * 402, arq.Conteudo.Length);
    }

    [Fact]
    public void Juros_padrao_legado_quando_conta_sem_juros()
    {
        Assert.Equal("0000000000017", Linhas(Itau.GerarRemessa(Ctx(0m), new[] { Parcela(1, 1, 1, 100m) }))[1][160..173]);
        // 3000,00 * 0.00166666 = 4,99998 -> 500 centavos
        Assert.Equal("0000000000500", Linhas(Itau.GerarRemessa(Ctx(0m), new[] { Parcela(1, 1, 1, 3000m) }))[1][160..173]);
    }

    [Fact]
    public void Juros_da_conta_5_por_mes_sobrescreve_e_equivale_ao_legado_em_centavos()
    {
        // 5%/mes / 30 = 0.0016666...; 100,00 -> 16.67 centavos -> 17 (igual ao legado)
        Assert.Equal("0000000000017", Linhas(Itau.GerarRemessa(Ctx(5m), new[] { Parcela(1, 1, 1, 100m) }))[1][160..173]);
        Assert.Equal("0000000000500", Linhas(Itau.GerarRemessa(Ctx(5m), new[] { Parcela(1, 1, 1, 3000m) }))[1][160..173]);
        // 6%/mes = 0.002/dia: 100,00 -> 20 centavos
        Assert.Equal("0000000000020", Linhas(Itau.GerarRemessa(Ctx(6m), new[] { Parcela(1, 1, 1, 100m) }))[1][160..173]);
    }

    [Fact]
    public void Texto_do_sacado_em_maiusculas_com_bytes_windows1252_e_linha_de_400_bytes()
    {
        var arq = Itau.GerarRemessa(Ctx(), new[] { Parcela(1, 1, 1, 10m, Sacado("A\u00e7\u00e3o S\u00e3o Jo\u00e3o")) });
        var b = arq.Conteudo;
        Assert.Equal(3 * 402, b.Length);
        for (var i = 0; i < 3; i++) { Assert.Equal((byte)13, b[i * 402 + 400]); Assert.Equal((byte)10, b[i * 402 + 401]); }
        var ini = 402 + 234; // nome do sacado no detalhe
        Assert.Equal(new byte[] { 0x41, 0xC7, 0xC3, 0x4F, 0x20, 0x53, 0xC3, 0x4F, 0x20, 0x4A, 0x4F, 0xC3, 0x4F }, b[ini..(ini + 13)]);
        Assert.Equal("A\u00c7\u00c3O S\u00c3O JO\u00c3O".PadRight(30), Linhas(arq)[1][234..264]);
    }

    [Fact]
    public void Caractere_fora_da_1252_e_decomposto_viram_espaco_e_NFC()
    {
        // U+4E2D fora da 1252 => espaco; "e" + U+0301 (decomposto) => U+00C9 (byte C9); euro (80) existe na 1252
        var d = Linhas(Itau.GerarRemessa(Ctx(), new[] { Parcela(1, 1, 1, 10m, Sacado("\u4e2dX e\u0301 \ud800Y")) }))[1];
        Assert.Equal((" X " + (char)0xC9 + "  Y").PadRight(30), d[234..264]);
        Assert.Equal(400, d.Length);
        Assert.Equal("\u20ac".ToUpperInvariant(), Cnab400Itau.Sanitizar("\u20ac"));
        Assert.Equal(" ", Cnab400Itau.Sanitizar("\u0007"));
    }

    [Fact]
    public void Nome_curto_alinha_a_esquerda_no_detalhe_e_a_direita_no_header_e_longo_trunca()
    {
        var curto = Linhas(Itau.GerarRemessa(Ctx(), new[] { Parcela(1, 1, 1, 10m, Sacado("ana")) }));
        Assert.Equal("ANA".PadRight(30), curto[1][234..264]);
        Assert.Equal("TECNOFIX COMERCIO LTDA".PadLeft(30), curto[0][46..76]);
        var ctx = new ContextoRemessa { Conta = Conta(), RazaoSocial = new string('e', 40), Cnpj = "12345678000195", Sequencial = 1, GeradoEm = new DateTime(2026, 12, 2) };
        var longo = Linhas(Itau.GerarRemessa(ctx, new[] { Parcela(1, 1, 1, 10m, Sacado(new string('x', 80))) }));
        Assert.Equal(new string('E', 30), longo[0][46..76]);
        Assert.Equal(new string('X', 30), longo[1][234..264]);
        Assert.All(longo, l => Assert.Equal(400, l.Length));
    }

    [Fact]
    public void Nome_longo_e_truncado_no_campo_sem_deslocar_layout()
    {
        var d = Linhas(Itau.GerarRemessa(Ctx(), new[] { Parcela(1, 1, 1, 10m, Sacado(new string('X', 80))) }))[1];
        Assert.Equal(400, d.Length);
        Assert.Equal(new string('X', 30), d[234..264]);
        Assert.Equal("000002", d[394..400]);
    }

    [Fact]
    public void NF_com_7_digitos_gera_Conflict()
    {
        Assert.Throws<ConflictException>(() => Itau.GerarRemessa(Ctx(), new[] { Parcela(1, 1234567, 1) }));
        Assert.Throws<ConflictException>(() => NossoNumeroBuilder.Montar("NF_PARCELA", 1234567, 1, null));
    }

    [Fact]
    public void NF_PARCELA_deterministico_e_distinto_para_A_a_F()
    {
        var nn = Enumerable.Range(1, 6).Select(p => NossoNumeroBuilder.Montar("NF_PARCELA", 12345, p, null)).ToList();
        Assert.Equal(6, nn.Distinct().Count());
        Assert.Equal(new[] { "0123451", "0123452", "0123453", "0123454", "0123455", "0123456" }, nn);
        Assert.Equal(nn, Enumerable.Range(1, 6).Select(p => NossoNumeroBuilder.Montar("NF_PARCELA", 12345, p, null)));
        Assert.Throws<ConflictException>(() => NossoNumeroBuilder.Montar("NF_PARCELA", 12345, 0, null));
        Assert.Throws<ConflictException>(() => NossoNumeroBuilder.Montar("NF_PARCELA", 12345, 10, null));
    }

    [Fact]
    public void SEQUENCIAL_usa_sequencia_com_zeros_e_estrategia_invalida_da_BadRequest()
    {
        Assert.Equal("0000042", NossoNumeroBuilder.Montar("SEQUENCIAL", 0, 1, 42));
        Assert.Throws<ConflictException>(() => NossoNumeroBuilder.Montar("SEQUENCIAL", 0, 1, 12345678));
        Assert.Throws<BadRequestException>(() => NossoNumeroBuilder.Montar("SEQUENCIAL", 0, 1, null));
        Assert.Throws<BadRequestException>(() => NossoNumeroBuilder.Montar("XYZ", 1, 1, 1));
    }

    [Fact]
    public void Nosso_numero_predefinido_e_usado_no_layout()
    {
        var p = Parcela(1, 12345, 2) with { NossoNumeroPreDefinido = "0000042" };
        var arq = Itau.GerarRemessa(Ctx(), new[] { p });
        Assert.Equal("0000042", Linhas(arq)[1][37..44]);
        Assert.Equal("0000042", arq.Itens[0].NossoNumero);
    }

    [Fact]
    public void Factory_codigo_desconhecido_da_BadRequest_e_conhecido_retorna_provedor()
    {
        var f = new ProvedorCobrancaFactory(new IProvedorCobranca[] { new Cnab400Itau() });
        Assert.Equal("CNAB400_ITAU", f.Obter("CNAB400_ITAU").Codigo);
        Assert.Throws<BadRequestException>(() => f.Obter("OUTRO"));
        Assert.True(f.Obter("CNAB400_ITAU").Capacidades.HasFlag(ProvedorCapacidades.RemessaArquivo));
    }
}
