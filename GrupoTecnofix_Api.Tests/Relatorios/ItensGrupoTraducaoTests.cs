using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Xunit.Abstractions;

namespace GrupoTecnofix_Api.Tests.Relatorios;

/// <summary>
/// Garante que as consultas de Fechamento por Item/Grupo e Vendas por Grupo sao traduziveis pelo
/// provider SQL Server. Nao conecta em banco: a falha de conexao e esperada; falha de traducao nao.
/// </summary>
public class ItensGrupoTraducaoTests
{
    private readonly ITestOutputHelper _o;
    public ItensGrupoTraducaoTests(ITestOutputHelper o) => _o = o;

    private static async Task AssertTraduz(Func<Task> acao)
    {
        try { await acao(); }
        catch (InvalidOperationException e) when (e.Message.Contains("could not be translated") || e.Message.Contains("LINQ expression"))
        {
            Assert.Fail("Consulta nao traduzivel pelo EF: " + e.Message);
        }
        catch (Exception) { /* sem banco: falha de conexao e esperada */ }
    }

    [Fact]
    public async Task Consultas_sao_traduziveis_para_SQL()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1,1;Database=x;User Id=a;Password=b;Connect Timeout=1;TrustServerCertificate=true").Options;
        using var db = new AppDbContext(opts);
        var repo = new ItensGrupoRepository(db);
        var f = new ItensGrupoFiltroDto { DataInicio = new DateTime(2026, 12, 1), DataFim = new DateTime(2026, 12, 31), Grupo = "120" };
        await AssertTraduz(() => repo.GetFechamentoItemSinteticoAsync(f, default));
        await AssertTraduz(() => repo.GetFechamentoItemAnaliticoAsync(f, default));
        await AssertTraduz(() => repo.GetFechamentoGrupoAsync(f, default));
        await AssertTraduz(() => repo.GetVendasGrupoAsync(f, default));
    }
}
