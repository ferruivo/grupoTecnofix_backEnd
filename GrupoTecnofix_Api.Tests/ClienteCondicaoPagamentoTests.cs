using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Utils;
using Xunit;

namespace GrupoTecnofix_Api.Tests;

public class ClienteCondicaoPagamentoTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-3)]
    public void Condicao_nula_ou_invalida_lanca_BadRequest(int? id)
    {
        var ex = Assert.Throws<BadRequestException>(() => ClientesService.ValidarCondicaoInformada(id));
        Assert.Equal("Condição de pagamento é obrigatória.", ex.Message);
    }

    [Fact]
    public void Condicao_positiva_passa() => ClientesService.ValidarCondicaoInformada(5);
}
