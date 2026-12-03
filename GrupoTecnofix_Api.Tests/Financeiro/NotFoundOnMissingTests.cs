using System.Reflection;
using GrupoTecnofix_Api.Controllers;
using GrupoTecnofix_Api.Controllers.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Financeiro;

public class NotFoundOnMissingTests
{
    private static ExceptionContext Ctx(Exception ex) =>
        new(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()), new List<IFilterMetadata>())
        { Exception = ex };

    [Fact]
    public void KeyNotFound_vira_404_com_mensagem()
    {
        var ctx = Ctx(new KeyNotFoundException("Parcela nao encontrada."));
        new NotFoundOnMissingAttribute().OnException(ctx);

        var r = Assert.IsType<NotFoundObjectResult>(ctx.Result);
        Assert.Equal(404, r.StatusCode);
        Assert.True(ctx.ExceptionHandled);
    }

    [Fact]
    public void Outras_excecoes_nao_sao_tratadas()
    {
        var ctx = Ctx(new InvalidOperationException("x"));
        new NotFoundOnMissingAttribute().OnException(ctx);
        Assert.Null(ctx.Result);
        Assert.False(ctx.ExceptionHandled);
    }

    private static bool Tem(Type t, string action)
        => t.GetMethod(action)!.GetCustomAttribute<NotFoundOnMissingAttribute>() != null;

    [Theory]
    [InlineData(typeof(TitulosReceberController), "Baixar")]
    [InlineData(typeof(TitulosReceberController), "BaixarLote")]
    [InlineData(typeof(TitulosReceberController), "Estornar")]
    [InlineData(typeof(TitulosReceberController), "Update")]
    [InlineData(typeof(TitulosReceberController), "Cancel")]
    [InlineData(typeof(TitulosPagarController), "Baixar")]
    [InlineData(typeof(TitulosPagarController), "BaixarLote")]
    [InlineData(typeof(TitulosPagarController), "Estornar")]
    [InlineData(typeof(TitulosPagarController), "Update")]
    [InlineData(typeof(RemessasController), "Cancelar")]
    [InlineData(typeof(RetornosController), "Processar")]
    public void Actions_de_escrita_tem_filtro(Type controller, string action)
        => Assert.True(Tem(controller, action));

    [Theory]
    [InlineData(typeof(TitulosReceberController), "GetById")]
    [InlineData(typeof(TitulosPagarController), "GetById")]
    [InlineData(typeof(RemessasController), "GetById")]
    [InlineData(typeof(RetornosController), "GetById")]
    public void GET_por_id_continua_sem_filtro_204(Type controller, string action)
        => Assert.False(Tem(controller, action));
}
