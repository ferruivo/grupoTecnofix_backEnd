using AutoMapper;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Dtos.PlanoConta;
using GrupoTecnofix_Api.Mappings;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Financeiro;

public class PlanosContaServiceTests
{
    private sealed class FakeUser : ICurrentUserService
    {
        public int GetUsuarioLogadoId() => 7;
    }

    private static (PlanosContaService svc, AppDbContext db) Criar()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new AppDbContext(opts);
        var mapper = new MapperConfiguration(c => c.AddProfile<PlanosContaProfile>(), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        return (new PlanosContaService(new PlanosContaRepository(db), new FakeUser(), mapper), db);
    }

    private static PlanoContaCreateDto Dto(string codigo, string natureza = "F", int? pai = null, bool ativo = true) => new()
    {
        IdPai = pai, Codigo = codigo, Descricao = "Plano " + codigo, Natureza = natureza, Ativo = ativo
    };

    [Fact]
    public async Task Raiz_tem_nivel_1_e_auditoria()
    {
        var (svc, db) = Criar();
        var id = await svc.CreateAsync(Dto("1"), default);
        var p = await db.PlanoConta.FindAsync(id);
        Assert.Equal(1, p!.Nivel);
        Assert.Null(p.IdPai);
        Assert.Equal(7, p.IdUsuarioCadastro);
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Filho_exige_pai_existente()
    {
        var (svc, db) = Criar();
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(Dto("1.1", pai: 999), default));
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Filho_com_natureza_diferente_do_pai_e_rejeitado()
    {
        var (svc, db) = Criar();
        var pai = await svc.CreateAsync(Dto("1", "F"), default);
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(Dto("1.1", "V", pai), default));
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Nivel_derivado_do_pai_e_nivel_4_rejeitado()
    {
        var (svc, db) = Criar();
        var n1 = await svc.CreateAsync(Dto("1"), default);
        var n2 = await svc.CreateAsync(Dto("1.1", pai: n1), default);
        var n3 = await svc.CreateAsync(Dto("1.1.1", pai: n2), default);
        Assert.Equal(2, (await db.PlanoConta.FindAsync(n2))!.Nivel);
        Assert.Equal(3, (await db.PlanoConta.FindAsync(n3))!.Nivel);
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(Dto("1.1.1.1", pai: n3), default));
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Codigo_duplicado_gera_conflito()
    {
        var (svc, db) = Criar();
        await svc.CreateAsync(Dto("1"), default);
        await Assert.ThrowsAsync<ConflictException>(() => svc.CreateAsync(Dto("1"), default));
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Update_para_codigo_de_outro_gera_conflito()
    {
        var (svc, db) = Criar();
        await svc.CreateAsync(Dto("1"), default);
        var id2 = await svc.CreateAsync(Dto("2"), default);
        var upd = await svc.GetByIdAsync(id2, default);
        upd.Codigo = "1";
        await Assert.ThrowsAsync<ConflictException>(() => svc.UpdateAsync(id2, upd, default));
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Natureza_invalida_e_rejeitada()
    {
        var (svc, db) = Criar();
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(Dto("1", "X"), default));
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Update_ignora_IdPai_Nivel_e_Natureza()
    {
        var (svc, db) = Criar();
        var n1 = await svc.CreateAsync(Dto("1", "F"), default);
        var outro = await svc.CreateAsync(Dto("2", "F"), default);
        var n2 = await svc.CreateAsync(Dto("1.1", "F", n1), default);
        var upd = await svc.GetByIdAsync(n2, default);
        upd.IdPai = outro;
        upd.Nivel = 3;
        upd.Natureza = "V";
        upd.Descricao = "Nova";
        await svc.UpdateAsync(n2, upd, default);
        var p = await db.PlanoConta.FindAsync(n2);
        Assert.Equal(n1, p!.IdPai);
        Assert.Equal(2, p.Nivel);
        Assert.Equal("F", p.Natureza);
        Assert.Equal("Nova", p.Descricao);
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Busca_por_codigo_ou_descricao()
    {
        var (svc, db) = Criar();
        await svc.CreateAsync(Dto("1.01"), default);
        await svc.CreateAsync(new PlanoContaCreateDto { Codigo = "2", Descricao = "Aluguel", Natureza = "F" }, default);
        Assert.Equal("1.01", Assert.Single(await svc.GetListAsync("1.0", default)).Codigo);
        Assert.Equal("2", Assert.Single(await svc.GetListAsync("Alug", default)).Codigo);
        var paged = await svc.GetPagedAsync(1, 20, "Aluguel", default);
        Assert.Single(paged.Items);
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Lookup_retorna_so_ativos_ordenado_por_codigo()
    {
        var (svc, db) = Criar();
        await svc.CreateAsync(Dto("2"), default);
        await svc.CreateAsync(Dto("1"), default);
        await svc.CreateAsync(Dto("3", ativo: false), default);
        var l = await svc.GetListAsync(null, default);
        Assert.Equal(new[] { "1", "2" }, l.Select(x => x.Codigo).ToArray());
        await db.DisposeAsync();
    }
}
