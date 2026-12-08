using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Relatorios;

/// <summary>Valida que a consulta do Faturamento por Cliente e traduzivel para SQL Server (sem conectar em banco).</summary>
public class FaturamentoClienteTraducaoTests
{
    [Fact]
    public async Task Consulta_e_traduzivel_para_SQL()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1,1;Database=x;User Id=a;Password=b;Connect Timeout=1;TrustServerCertificate=true").Options;
        using var db = new AppDbContext(opts);
        var repo = new FaturamentoClienteRepository(db);
        try { await repo.GetLinhasAsync(new FaturamentoClienteFiltroDto { SomenteVendas = true, IdCliente = 1 }, 2026, 2026, default); }
        catch (InvalidOperationException e) when (e.Message.Contains("could not be translated") || e.Message.Contains("LINQ expression"))
        {
            Assert.Fail("Consulta nao traduzivel pelo EF: " + e.Message);
        }
        catch (Exception) { /* sem banco: falha de conexao e esperada */ }
    }
}
