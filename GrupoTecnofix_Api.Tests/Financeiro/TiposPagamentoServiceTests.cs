using AutoMapper;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Dtos.TipoPagamento;
using GrupoTecnofix_Api.Mappings;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Financeiro;

public class TiposPagamentoServiceTests
{
    private sealed class FakeUser : ICurrentUserService
    {
        public int GetUsuarioLogadoId() => 7;
    }

    private static (TiposPagamentoService svc, AppDbContext db) Criar()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new AppDbContext(opts);
        var mapper = new MapperConfiguration(c => c.AddProfile<TiposPagamentoProfile>(), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        return (new TiposPagamentoService(new TiposPagamentoRepository(db), new FakeUser(), mapper), db);
    }

    private static TipoPagamentoCreateDto Dto(string desc, bool ativo = true) => new() { Descricao = desc, Ativo = ativo };

    [Fact]
    public async Task Cria_com_auditoria()
    {
        var (svc, db) = Criar();
        var id = await svc.CreateAsync(Dto("Boleto"), default);
        Assert.Equal(7, (await db.TipoPagamentos.FindAsync(id))!.IdUsuarioCadastro);
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Descricao_duplicada_case_insensitive_gera_conflito()
    {
        var (svc, db) = Criar();
        await svc.CreateAsync(Dto("Boleto"), default);
        await Assert.ThrowsAsync<ConflictException>(() => svc.CreateAsync(Dto("  bOLeto "), default));
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Update_para_descricao_de_outro_gera_conflito_mas_mesma_propria_ok()
    {
        var (svc, db) = Criar();
        await svc.CreateAsync(Dto("Boleto"), default);
        var id2 = await svc.CreateAsync(Dto("Pix"), default);
        var upd = await svc.GetByIdAsync(id2, default);
        await svc.UpdateAsync(id2, upd, default);
        upd.Descricao = "BOLETO";
        await Assert.ThrowsAsync<ConflictException>(() => svc.UpdateAsync(id2, upd, default));
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Lookup_retorna_so_ativos()
    {
        var (svc, db) = Criar();
        await svc.CreateAsync(Dto("Pix"), default);
        await svc.CreateAsync(Dto("Cheque", false), default);
        var l = await svc.GetListAsync(null, default);
        Assert.Single(l);
        Assert.Equal("Pix", l[0].Descricao);
        await db.DisposeAsync();
    }
}
