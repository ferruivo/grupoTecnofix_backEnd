using GrupoTecnofix_Api.Utils;
using Xunit;

namespace GrupoTecnofix_Api.Tests;

public class NotaFiscalRespostaEmissaoTests
{
    [Fact]
    public void Autorizado_na_raiz_autoriza_e_dispara_contas_a_receber()
    {
        var d = NotaFiscalRespostaEmissao.Decidir(false, "autorizado", null);
        Assert.Equal("AUTORIZADA", d.Status);
        Assert.Equal("1", d.TipoEvento);
        Assert.True(d.DisparaContasReceber);
    }

    [Fact]
    public void Autorizado_em_autorizacao_status_autoriza()
    {
        var d = NotaFiscalRespostaEmissao.Decidir(false, null, "Autorizado");
        Assert.Equal("AUTORIZADA", d.Status);
        Assert.True(d.DisparaContasReceber);
    }

    [Theory]
    [InlineData("pendente", null)]
    [InlineData(null, "pendente")]
    [InlineData("processando", null)]
    [InlineData(null, null)]
    [InlineData("", "")]
    public void Pendente_ou_ausente_fica_em_processamento_sem_gerar_titulo(string? raiz, string? auth)
    {
        var d = NotaFiscalRespostaEmissao.Decidir(false, raiz, auth);
        Assert.Equal("EM_PROCESSAMENTO", d.Status);
        Assert.Null(d.TipoEvento);
        Assert.False(d.DisparaContasReceber);
    }

    [Theory]
    [InlineData("denegado", null)]
    [InlineData(null, "denegado")]
    [InlineData("autorizado", "denegado")]
    public void Denegado_vira_rejeitada_sem_gerar_titulo(string? raiz, string? auth)
    {
        var d = NotaFiscalRespostaEmissao.Decidir(false, raiz, auth);
        Assert.Equal("REJEITADA", d.Status);
        Assert.Equal("2", d.TipoEvento);
        Assert.False(d.DisparaContasReceber);
    }

    [Theory]
    [InlineData("rejeitado")]
    [InlineData("autorizado")]
    [InlineData(null)]
    public void Erro_http_ou_rejeitado_continua_rejeitada(string? status)
    {
        var d = NotaFiscalRespostaEmissao.Decidir(true, status, null);
        Assert.Equal("REJEITADA", d.Status);
        Assert.Equal("2", d.TipoEvento);
        Assert.False(d.DisparaContasReceber);
    }

    [Fact]
    public void Atualizar_situacao_promove_em_processamento_para_autorizada_uma_unica_vez()
    {
        var promove = NotaFiscalSituacaoMapper.Decidir("autorizado", "EM_PROCESSAMENTO");
        Assert.True(promove.Alterou);
        Assert.Equal("AUTORIZADA", promove.NovoStatus);

        var repete = NotaFiscalSituacaoMapper.Decidir("autorizado", "AUTORIZADA");
        Assert.False(repete.Alterou); // não repete o hook (sem título duplicado)
    }

    [Fact]
    public void Atualizar_situacao_converte_em_processamento_denegado_em_rejeitada()
    {
        var d = NotaFiscalSituacaoMapper.Decidir("denegado", "EM_PROCESSAMENTO");
        Assert.True(d.Alterou);
        Assert.Equal("REJEITADA", d.NovoStatus);
    }
}
