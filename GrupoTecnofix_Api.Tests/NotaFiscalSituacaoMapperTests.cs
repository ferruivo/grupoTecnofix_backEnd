using GrupoTecnofix_Api.Utils;
using Xunit;

namespace GrupoTecnofix_Api.Tests;

public class NotaFiscalSituacaoMapperTests
{
    [Theory]
    [InlineData("autorizado", "REJEITADA", "AUTORIZADA", "1")]
    [InlineData("autorizado", "ENVIADA", "AUTORIZADA", "1")]
    [InlineData("AUTORIZADO", "enviada", "AUTORIZADA", "1")]
    [InlineData("cancelado", "AUTORIZADA", "CANCELADA", "3")]
    [InlineData("cancelado", "ENVIADA", "CANCELADA", "3")]
    [InlineData("rejeitado", "ENVIADA", "REJEITADA", "2")]
    [InlineData("denegado", "ENVIADA", "REJEITADA", "2")]
    public void Transicoes_que_alteram(string acbr, string local, string esperado, string tipoEvento)
    {
        var d = NotaFiscalSituacaoMapper.Decidir(acbr, local);

        Assert.True(d.Alterou);
        Assert.Equal(esperado, d.NovoStatus);
        Assert.Equal(tipoEvento, d.TipoEvento);
    }

    [Theory]
    [InlineData("pendente")]
    [InlineData("erro")]
    [InlineData("encerrado")]
    [InlineData("qualquer")]
    [InlineData("")]
    [InlineData(null)]
    public void Status_nao_conclusivo_nao_altera(string? acbr)
    {
        var d = NotaFiscalSituacaoMapper.Decidir(acbr, "ENVIADA");

        Assert.False(d.Alterou);
        Assert.Equal("ENVIADA", d.NovoStatus);
        Assert.Null(d.TipoEvento);
        Assert.False(string.IsNullOrWhiteSpace(d.Mensagem));
    }

    [Theory]
    [InlineData("rejeitado", "AUTORIZADA")]
    [InlineData("denegado", "AUTORIZADA")]
    [InlineData("rejeitado", "CANCELADA")]
    [InlineData("autorizado", "CANCELADA")]
    [InlineData("pendente", "AUTORIZADA")]
    [InlineData("erro", "CANCELADA")]
    public void Nao_rebaixa_nota_autorizada_ou_cancelada(string acbr, string local)
    {
        var d = NotaFiscalSituacaoMapper.Decidir(acbr, local);

        Assert.False(d.Alterou);
        Assert.Equal(local, d.NovoStatus);
        Assert.Null(d.TipoEvento);
    }

    [Theory]
    [InlineData("autorizado", "AUTORIZADA")]
    [InlineData("cancelado", "CANCELADA")]
    [InlineData("rejeitado", "REJEITADA")]
    [InlineData("denegado", "REJEITADA")]
    public void Idempotente_reaplicar_resultado_nao_altera(string acbr, string local)
    {
        var primeira = NotaFiscalSituacaoMapper.Decidir(acbr, "ENVIADA");
        var segunda = NotaFiscalSituacaoMapper.Decidir(acbr, primeira.NovoStatus);

        Assert.Equal(local, primeira.NovoStatus);
        Assert.False(segunda.Alterou);
        Assert.Equal(local, segunda.NovoStatus);
        Assert.Null(segunda.TipoEvento);
    }

    [Fact]
    public void Status_local_nulo_e_tratado_como_vazio()
    {
        var d = NotaFiscalSituacaoMapper.Decidir("autorizado", null);

        Assert.True(d.Alterou);
        Assert.Equal("AUTORIZADA", d.NovoStatus);
    }
}
