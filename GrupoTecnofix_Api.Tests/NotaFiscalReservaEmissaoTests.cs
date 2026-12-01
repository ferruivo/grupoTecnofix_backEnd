using GrupoTecnofix_Api.Utils;
using Xunit;

namespace GrupoTecnofix_Api.Tests;

public class NotaFiscalReservaEmissaoTests
{
    private static readonly DateTime Agora = new(2026, 1, 1, 12, 0, 0);

    [Theory]
    [InlineData("RASCUNHO")]
    [InlineData("DIGITADA")]
    [InlineData("REJEITADA")]
    [InlineData("rejeitada")]
    [InlineData(null)]
    [InlineData("")]
    public void Pode_reservar(string? status)
        => Assert.Equal(MotivoReservaEmissao.Permitida, NotaFiscalReservaEmissao.Avaliar(status, null, null, Agora));

    [Theory]
    [InlineData("AUTORIZADA")]
    [InlineData("autorizada")]
    [InlineData(" Cancelada ")]
    public void Autorizada_ou_cancelada_nao(string status)
        => Assert.Equal(MotivoReservaEmissao.JaAutorizadaOuCancelada, NotaFiscalReservaEmissao.Avaliar(status, null, null, Agora));

    [Fact]
    public void Protocolo_preenchido_nao()
        => Assert.Equal(MotivoReservaEmissao.JaAutorizadaOuCancelada, NotaFiscalReservaEmissao.Avaliar("REJEITADA", "123", null, Agora));

    [Fact]
    public void Protocolo_em_branco_ignorado()
        => Assert.Equal(MotivoReservaEmissao.Permitida, NotaFiscalReservaEmissao.Avaliar("RASCUNHO", "  ", null, Agora));

    [Theory]
    [InlineData("EM_PROCESSAMENTO")]
    [InlineData("em_processamento")]
    public void Em_processamento_recente_nao(string status)
        => Assert.Equal(MotivoReservaEmissao.EmProcessamento,
            NotaFiscalReservaEmissao.Avaliar(status, null, Agora.AddMinutes(-1), Agora));

    [Fact]
    public void Em_processamento_velho_pode()
        => Assert.Equal(MotivoReservaEmissao.Permitida,
            NotaFiscalReservaEmissao.Avaliar("EM_PROCESSAMENTO", null, Agora.AddMinutes(-6), Agora));

    [Fact]
    public void Em_processamento_sem_data_pode()
        => Assert.Equal(MotivoReservaEmissao.Permitida,
            NotaFiscalReservaEmissao.Avaliar("EM_PROCESSAMENTO", null, null, Agora));

    [Fact]
    public void Mensagens()
    {
        Assert.Null(NotaFiscalReservaEmissao.Mensagem(MotivoReservaEmissao.Permitida));
        Assert.Contains("já foi autorizada", NotaFiscalReservaEmissao.Mensagem(MotivoReservaEmissao.JaAutorizadaOuCancelada));
        Assert.Contains("em andamento", NotaFiscalReservaEmissao.Mensagem(MotivoReservaEmissao.EmProcessamento));
    }
}
