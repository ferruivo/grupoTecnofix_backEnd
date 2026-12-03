using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Financeiro;

// HasDefaultValue(true) fazia o EF tratar Ativo=false (sentinel do bool) como "nao informado" e gravar o default (true).
public class AtivoPersistenciaTests
{
    private static AppDbContext NovoDb()
        => new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Theory]
    [InlineData(typeof(ContaBancarium))]
    [InlineData(typeof(PlanoContum))]
    [InlineData(typeof(TipoPagamento))]
    public void Ativo_nao_tem_default_do_EF_e_nunca_e_gerado(Type entidade)
    {
        using var db = NovoDb();
        var prop = db.Model.FindEntityType(entidade)!.FindProperty("Ativo")!;
        Assert.False(prop.TryGetDefaultValue(out var padrao) && padrao is true, "Ativo nao pode ter HasDefaultValue(true)");
        Assert.Equal(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never, prop.ValueGenerated);
    }

    [Fact]
    public async Task Cria_conta_plano_e_tipo_inativos_grava_inativo()
    {
        var db = NovoDb();
        db.ContaBancaria.Add(new ContaBancarium
        {
            IdContaBancaria = 1, IdEmpresa = 1, Descricao = "x", CodigoBanco = "341", Agencia = "1", Conta = "1", ContaDigito = "1",
            Carteira = "109", Provedor = "CNAB400_ITAU", EstrategiaNossoNumero = "NF_PARCELA", Ativo = false, DataCadastro = DateTime.Now
        });
        db.PlanoConta.Add(new PlanoContum { IdPlanoConta = 1, Codigo = "1", Descricao = "p", Nivel = 1, Natureza = "D", Ativo = false });
        db.TipoPagamentos.Add(new TipoPagamento { IdTipoPagamento = 1, Descricao = "t", Ativo = false });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        Assert.False((await db.ContaBancaria.AsNoTracking().SingleAsync()).Ativo);
        Assert.False((await db.PlanoConta.AsNoTracking().SingleAsync()).Ativo);
        Assert.False((await db.TipoPagamentos.AsNoTracking().SingleAsync()).Ativo);
    }
}
