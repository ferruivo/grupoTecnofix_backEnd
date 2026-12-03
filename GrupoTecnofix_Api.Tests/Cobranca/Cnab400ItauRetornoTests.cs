using Microsoft.Extensions.Configuration;
using GrupoTecnofix_Api.BLL.Cobranca;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Xunit;
using static GrupoTecnofix_Api.Tests.Cobranca.RetornoArquivoBuilder;

namespace GrupoTecnofix_Api.Tests.Cobranca;

// Parser NAO validado contra arquivo real: arquivos sinteticos montados nas posicoes da tabela de layout.
public class Cnab400ItauRetornoTests
{
    private static ContaBancarium Conta(int empresa = 1) => new() { IdContaBancaria = 1, IdEmpresa = empresa, Provedor = "CNAB400_ITAU" };
    private static readonly Cnab400Itau P = new();
    private static ResultadoRetorno Ler(byte[] b, int empresa = 1) => P.LerRetorno(Conta(empresa), Stream(b));

    [Fact]
    public void Le_liquidacao_com_valores_divididos_por_100_e_nosso_numero_do_eco()
    {
        var b = Arquivo(new[] { Detalhe("0123453", "06", pago: 1234.56m, juros: 12.34m, desconto: 5.00m,
            dataOcorrencia: new DateOnly(2026, 11, 30), credito: new DateOnly(2026, 12, 1)) });
        var o = Assert.Single(Ler(b).Ocorrencias);
        Assert.Equal("0123453", o.NossoNumero);
        Assert.Equal(TipoOcorrencia.Liquidado, o.Tipo);
        Assert.Equal(1234.56m, o.ValorPago);
        Assert.Equal(12.34m, o.Juros);
        Assert.Equal(5.00m, o.Desconto);
        Assert.Null(o.Erro);
    }

    [Theory]
    [InlineData("02", TipoOcorrencia.EntradaConfirmada)]
    [InlineData("03", TipoOcorrencia.Rejeitado)]
    [InlineData("06", TipoOcorrencia.Liquidado)]
    [InlineData("07", TipoOcorrencia.Liquidado)]
    [InlineData("08", TipoOcorrencia.Liquidado)]
    [InlineData("09", TipoOcorrencia.Baixado)]
    [InlineData("10", TipoOcorrencia.Baixado)]
    [InlineData("23", TipoOcorrencia.Protestado)]
    [InlineData("24", TipoOcorrencia.Protestado)]
    [InlineData("15", TipoOcorrencia.Outra)]   // legado so trata 6..8 como liquidacao
    [InlineData("14", TipoOcorrencia.Outra)]
    public void Mapeia_ocorrencias(string cod, TipoOcorrencia esperado)
    {
        var o = Assert.Single(Ler(Arquivo(new[] { Detalhe("0123451", cod, pago: 10m, erros: cod == "03" ? "0305" : null) })).Ocorrencias);
        Assert.Equal(esperado, o.Tipo);
        Assert.Equal(cod, o.CodigoOcorrencia);
    }

    [Fact]
    public void Rejeicao_guarda_motivos_em_Erro()
    {
        var o = Assert.Single(Ler(Arquivo(new[] { Detalhe("0123451", "03", erros: "03  0500") })).Ocorrencias);
        Assert.Equal(TipoOcorrencia.Rejeitado, o.Tipo);
        Assert.Contains("03", o.Erro);
        Assert.Contains("05", o.Erro);
    }

    [Fact]
    public void Empresa_1_usa_data_de_credito_e_outras_usam_data_da_ocorrencia()
    {
        var b = Arquivo(new[] { Detalhe("0123451", "06", pago: 10m, dataOcorrencia: new DateOnly(2026, 11, 30), credito: new DateOnly(2026, 12, 2)) });
        Assert.Equal(new DateOnly(2026, 12, 2), Ler(b, empresa: 1).Ocorrencias[0].DataPagamento);
        Assert.Equal(new DateOnly(2026, 11, 30), Ler(b, empresa: 2).Ocorrencias[0].DataPagamento);
    }

    private static readonly DateOnly Hoje = DateOnly.FromDateTime(DateTime.Today);

    [Fact]
    public void Credito_futuro_usa_data_da_ocorrencia_e_sem_ocorrencia_valida_futura_usa_hoje()
    {
        var b = Arquivo(new[] { Detalhe("0123451", "06", pago: 10m, dataOcorrencia: Hoje.AddDays(-1), credito: Hoje.AddDays(3)) });
        var o = Assert.Single(Ler(b, empresa: 1).Ocorrencias);
        Assert.Null(o.Erro);
        Assert.Equal(Hoje.AddDays(-1), o.DataPagamento);

        var b2 = Arquivo(new[] { Detalhe("0123451", "06", pago: 10m, dataOcorrencia: Hoje.AddDays(2), credito: Hoje.AddDays(3)) });
        Assert.Equal(Hoje, Ler(b2, empresa: 1).Ocorrencias[0].DataPagamento);
    }

    [Fact]
    public void Empresa_fora_da_lista_usa_data_da_ocorrencia_mesmo_com_credito_futuro()
    {
        var b = Arquivo(new[] { Detalhe("0123451", "06", pago: 10m, dataOcorrencia: Hoje.AddDays(-2), credito: Hoje.AddDays(3)) });
        Assert.Equal(Hoje.AddDays(-2), Ler(b, empresa: 2).Ocorrencias[0].DataPagamento);
    }

    private static Cnab400Itau ComEmpresas(params string[] ids)
    {
        var dict = new Dictionary<string, string?>();
        for (var i = 0; i < ids.Length; i++) dict[$"{Cnab400Itau.ChaveEmpresasDataCredito}:{i}"] = ids[i];
        return new Cnab400Itau(new Microsoft.Extensions.Configuration.ConfigurationBuilder().AddInMemoryCollection(dict).Build());
    }

    [Fact]
    public void Empresas_que_usam_credito_vem_da_configuracao()
    {
        var b = Arquivo(new[] { Detalhe("0123451", "06", pago: 10m, dataOcorrencia: new DateOnly(2026, 11, 30), credito: new DateOnly(2026, 12, 2)) });
        var p = ComEmpresas("2");
        Assert.Equal(new DateOnly(2026, 12, 2), p.LerRetorno(Conta(2), Stream(b)).Ocorrencias[0].DataPagamento);
        Assert.Equal(new DateOnly(2026, 11, 30), p.LerRetorno(Conta(1), Stream(b)).Ocorrencias[0].DataPagamento);
        // sem configuracao: default [1] (legado)
        var padrao = new Cnab400Itau(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Assert.Equal(new DateOnly(2026, 12, 2), padrao.LerRetorno(Conta(1), Stream(b)).Ocorrencias[0].DataPagamento);
    }

    [Fact]
    public void Empresa_1_sem_data_de_credito_valida_vira_item_com_erro_e_nao_lanca()
    {
        var linha = Detalhe("0123451", "06", pago: 10m);
        linha = linha.Remove(295, 6).Insert(295, "000000");
        var o = Assert.Single(Ler(Arquivo(new[] { linha }), empresa: 1).Ocorrencias);
        Assert.Equal(TipoOcorrencia.Outra, o.Tipo);
        Assert.NotNull(o.Erro);
    }

    [Fact]
    public void Linha_de_detalhe_ruim_nao_lanca_e_as_demais_sao_lidas()
    {
        var ruim = Detalhe("0123451", "06", pago: 10m).Remove(253, 13).Insert(253, "ABCDEFGHIJKLM");
        var r = Ler(Arquivo(new[] { ruim, Detalhe("0123452", "06", pago: 20m) }));
        Assert.Equal(2, r.Ocorrencias.Count);
        Assert.NotNull(r.Ocorrencias[0].Erro);
        Assert.Equal(TipoOcorrencia.Outra, r.Ocorrencias[0].Tipo);
        Assert.Null(r.Ocorrencias[1].Erro);
        Assert.Equal(20m, r.Ocorrencias[1].ValorPago);
    }

    [Fact]
    public void Nosso_numero_ilegivel_vira_erro()
    {
        var o = Assert.Single(Ler(Arquivo(new[] { Detalhe("ABCDEFG", "06", pago: 10m) })).Ocorrencias);
        Assert.NotNull(o.Erro);
        Assert.Equal(TipoOcorrencia.Outra, o.Tipo);
    }

    [Fact]
    public void Nosso_numero_em_branco_no_38_44_e_erro_sem_fallback_para_63_70()
    {
        // 63-70 preenchido com digitos NAO e usado como chave.
        var linha = Detalhe("       ", "06", pago: 10m).Remove(62, 8).Insert(62, "01234510");
        var o = Assert.Single(Ler(Arquivo(new[] { linha })).Ocorrencias);
        Assert.Equal("", o.NossoNumero);
        Assert.NotNull(o.Erro);
    }

    [Fact]
    public void Le_campos_de_conferencia_seu_numero_valor_do_titulo_e_vencimento()
    {
        var b = Arquivo(new[] { Detalhe("0123451", "06", pago: 10m, seuNumero: "12345", valorTitulo: 99.90m, vencimento: new DateOnly(2026, 12, 5)) });
        var o = Assert.Single(Ler(b).Ocorrencias);
        Assert.Equal("12345", o.SeuNumero);
        Assert.Equal(99.90m, o.ValorTitulo);
        Assert.Equal(new DateOnly(2026, 12, 5), o.Vencimento);
    }

    [Fact]
    public void Campos_de_conferencia_ilegiveis_viram_null()
    {
        var linha = Detalhe("0123451", "06", pago: 10m).Remove(146, 6).Insert(146, "999999").Remove(152, 13).Insert(152, "             ");
        var o = Assert.Single(Ler(Arquivo(new[] { linha })).Ocorrencias);
        Assert.Null(o.Vencimento);
        Assert.Null(o.ValorTitulo);
        Assert.Null(o.Erro);
    }

    [Fact]
    public void Aceita_LF_e_ultima_linha_vazia()
    {
        var b = Arquivo(new[] { Detalhe("0123451", "06", pago: 10m) }, nl: "\n", nlFinal: true);
        Assert.Single(Ler(b).Ocorrencias);
        var b2 = Arquivo(new[] { Detalhe("0123451", "06", pago: 10m) }, nl: "\r\n", nlFinal: false);
        Assert.Single(Ler(b2).Ocorrencias);
    }

    [Fact]
    public void Arquivo_sem_detalhes_e_valido()
        => Assert.Empty(Ler(Arquivo(Array.Empty<string>())).Ocorrencias);

    [Fact]
    public void Acentos_em_1252_nao_quebram_o_tamanho_das_linhas()
    {
        var linha = Detalhe("0123451", "06", pago: 10m).Remove(314, 14).Insert(314, "JOSÉ AÇAÍ ÑOÑO");
        var o = Assert.Single(Ler(Arquivo(new[] { linha })).Ocorrencias);
        Assert.Null(o.Erro);
    }

    public static IEnumerable<object[]> Invalidos()
    {
        yield return new object[] { Array.Empty<byte>() };
        yield return new object[] { Cnab400Itau.Windows1252.GetBytes("   \r\n") };
        yield return new object[] { Arquivo(new[] { Detalhe("0123451") }, header: Header()[..399]) };                // header curto
        yield return new object[] { Arquivo(new[] { Detalhe("0123451")[..399] }) };                                  // detalhe curto
        yield return new object[] { Arquivo(new[] { Detalhe("0123451") + " " }) };                                   // detalhe longo
        yield return new object[] { Arquivo(new[] { Detalhe("0123451") }, header: Linha((1, "01REMESSA01COBRANCA"))) }; // header de remessa
        yield return new object[] { Arquivo(new[] { Detalhe("0123451") }, header: Header("237")) };                  // outro banco
        yield return new object[] { Arquivo(new[] { Detalhe("0123451") }, comTrailer: false) };                      // sem trailer
        yield return new object[] { Arquivo(new[] { Detalhe("0123451"), "", Detalhe("0123452") }) };                  // linha vazia no meio
    }

    [Theory]
    [MemberData(nameof(Invalidos))]
    public void Arquivo_estruturalmente_invalido_lanca_BadRequest(byte[] bytes)
        => Assert.Throws<BadRequestException>(() => Ler(bytes));
}
