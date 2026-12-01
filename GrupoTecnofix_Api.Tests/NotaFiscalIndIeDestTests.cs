using GrupoTecnofix_Api.BLL.Services;
using Xunit;

namespace GrupoTecnofix_Api.Tests
{
    public class NotaFiscalIndIeDestTests
    {
        [Theory]
        [InlineData("123.456.789.110", 1, "123456789110")]
        [InlineData(" 110042490114 ", 1, "110042490114")]
        [InlineData("ISENTO", 2, null)]
        [InlineData("isento", 2, null)]
        [InlineData("", 9, null)]
        [InlineData("   ", 9, null)]
        [InlineData(null, 9, null)]
        [InlineData("N/A", 9, null)]
        public void ResolverIndIeDest_segue_o_cadastro(string? ie, int esperado, string? ieEsperada)
        {
            var ind = NotaFiscalService.ResolverIndIeDest(ie, out var ieEnvio);

            Assert.Equal(esperado, ind);
            Assert.Equal(ieEsperada, ieEnvio);
        }
    }
}
