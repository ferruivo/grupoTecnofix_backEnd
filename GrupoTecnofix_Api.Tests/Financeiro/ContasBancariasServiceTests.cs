using AutoMapper;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Dtos.ContaBancaria;
using GrupoTecnofix_Api.Mappings;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Financeiro;

public class ContasBancariasServiceTests
{
    private sealed class FakeUser : ICurrentUserService
    {
        public int GetUsuarioLogadoId() => 7;
    }

    private static Empresa Emp(int id) => new()
    {
        IdEmpresa = id, Bairro = "b", Cep = "00000000", Cnpj = "0", Endereco = "e", NomeFantasia = "f", RazaoSocial = "r", Regime = "1"
    };

    private static (ContasBancariasService svc, AppDbContext db) Criar()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new AppDbContext(opts);
        db.Empresas.AddRange(Emp(1), Emp(2));
        db.SaveChanges();
        var mapper = new MapperConfiguration(c => c.AddProfile<ContasBancariasProfile>(), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        return (new ContasBancariasService(new ContasBancariasRepository(db), new FakeUser(), mapper), db);
    }

    private static ContaBancariaCreateDto Dto(string desc, bool padrao, int empresa = 1,
        string provedor = "CNAB400_ITAU", string estrategia = "NF_PARCELA") => new()
    {
        IdEmpresa = empresa, Descricao = desc, CodigoBanco = "341", Agencia = "1234", Conta = "56789",
        Provedor = provedor, EstrategiaNossoNumero = estrategia, Padrao = padrao, Ativo = true
    };

    [Fact]
    public async Task Cria_conta_padrao_e_retorna_como_padrao()
    {
        var (svc, db) = Criar();
        var id = await svc.CreateAsync(Dto("Itau", true), default);

        var padrao = await svc.GetContaPadraoAsync(1);
        Assert.Equal(id, padrao.IdContaBancaria);
        Assert.Equal(7, padrao.IdUsuarioCadastro);
        Assert.Equal(1, padrao.ProximaSequenciaRemessa);
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Marcar_segunda_como_padrao_desmarca_a_primeira()
    {
        var (svc, db) = Criar();
        var id1 = await svc.CreateAsync(Dto("A", true), default);
        var id2 = await svc.CreateAsync(Dto("B", true), default);

        var contas = await db.ContaBancaria.AsNoTracking().ToListAsync();
        Assert.False(contas.Single(c => c.IdContaBancaria == id1).Padrao);
        Assert.True(contas.Single(c => c.IdContaBancaria == id2).Padrao);
        Assert.Equal(1, contas.Count(c => c.Padrao));
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Update_para_padrao_desmarca_outra_da_mesma_empresa_apenas()
    {
        var (svc, db) = Criar();
        var id1 = await svc.CreateAsync(Dto("A", true), default);
        var outraEmpresa = await svc.CreateAsync(Dto("X", true, empresa: 2), default);
        var id2 = await svc.CreateAsync(Dto("B", false), default);

        var upd = await svc.GetByIdAsync(id2, default);
        upd.Padrao = true;
        await svc.UpdateAsync(id2, upd, default);

        var contas = await db.ContaBancaria.AsNoTracking().ToListAsync();
        Assert.False(contas.Single(c => c.IdContaBancaria == id1).Padrao);
        Assert.True(contas.Single(c => c.IdContaBancaria == id2).Padrao);
        Assert.True(contas.Single(c => c.IdContaBancaria == outraEmpresa).Padrao);
        await db.DisposeAsync();
    }

    [Fact]
    public async Task GetContaPadrao_sem_conta_lanca_KeyNotFound()
    {
        var (svc, db) = Criar();
        await Assert.ThrowsAsync<KeyNotFoundException>(() => svc.GetContaPadraoAsync(1));
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Provedor_invalido_lanca()
    {
        var (svc, db) = Criar();
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(Dto("A", false, provedor: "XYZ"), default));
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Estrategia_invalida_lanca()
    {
        var (svc, db) = Criar();
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(Dto("A", false, estrategia: "OUTRA"), default));
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Sequencia_menor_que_1_lanca_e_valida_altera()
    {
        var (svc, db) = Criar();
        var id = await svc.CreateAsync(Dto("A", false), default);
        await Assert.ThrowsAsync<BadRequestException>(() => svc.UpdateSequenciaRemessaAsync(id, 0, default));

        await svc.UpdateSequenciaRemessaAsync(id, 10, default);
        var c = await db.ContaBancaria.AsNoTracking().SingleAsync();
        Assert.Equal(10, c.ProximaSequenciaRemessa);
        Assert.Equal(7, c.IdUsuarioAlteracao);
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Update_nao_altera_ProximaSequenciaRemessa()
    {
        var (svc, db) = Criar();
        var id = await svc.CreateAsync(Dto("A", false), default);
        var upd = await svc.GetByIdAsync(id, default);
        upd.ProximaSequenciaRemessa = 99;
        upd.Descricao = "Nova";
        await svc.UpdateAsync(id, upd, default);

        var c = await db.ContaBancaria.AsNoTracking().SingleAsync();
        Assert.Equal(1, c.ProximaSequenciaRemessa);
        Assert.Equal("Nova", c.Descricao);
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Update_id_inexistente_lanca_KeyNotFound()
    {
        var (svc, db) = Criar();
        var dto = new ContaBancariaUpdateDto { IdEmpresa = 1, Provedor = "CNAB400_ITAU", EstrategiaNossoNumero = "NF_PARCELA" };
        await Assert.ThrowsAsync<KeyNotFoundException>(() => svc.UpdateAsync(999, dto, default));
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Update_trocando_empresa_move_o_padrao_corretamente()
    {
        var (svc, db) = Criar();
        var idA = await svc.CreateAsync(Dto("A", true, empresa: 1), default);
        var idB = await svc.CreateAsync(Dto("B", true, empresa: 2), default);

        var upd = await svc.GetByIdAsync(idA, default);
        upd.IdEmpresa = 2;
        await svc.UpdateAsync(idA, upd, default);

        var contas = await db.ContaBancaria.AsNoTracking().ToListAsync();
        Assert.True(contas.Single(c => c.IdContaBancaria == idA).Padrao);
        Assert.Equal(2, contas.Single(c => c.IdContaBancaria == idA).IdEmpresa);
        Assert.False(contas.Single(c => c.IdContaBancaria == idB).Padrao);
        await db.DisposeAsync();
    }

    [Fact]
    public async Task Empresa_inexistente_lanca_BadRequest()
    {
        var (svc, db) = Criar();
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(Dto("A", false, empresa: 99), default));
        await db.DisposeAsync();
    }

    // ---- retry da estrategia de execucao (9c) ----
    private sealed class TransienteTeste : Exception { }

    private sealed class RetryDb : AppDbContext
    {
        public int FalharNaChamada { get; set; }   // N-esimo SaveChanges (1-based) falha de forma transitoria
        private int _chamadas;
        public RetryDb(DbContextOptions<AppDbContext> o) : base(o) { }
        public override Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            if (FalharNaChamada > 0 && ++_chamadas == FalharNaChamada) throw new TransienteTeste();
            return base.SaveChangesAsync(ct);
        }
    }

    // Simula o ExecutionStrategy: reexecuta o delegate no mesmo contexto (com o estado rastreado remanescente).
    private sealed class RetryRepo : ContasBancariasRepository
    {
        public int Execucoes { get; private set; }
        public RetryRepo(AppDbContext db) : base(db) { }
        public override async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct)
        {
            for (var t = 0; ; t++)
            {
                Execucoes++;
                try { await base.ExecuteInTransactionAsync(action, ct); return; }
                catch (TransienteTeste) when (t < 2) { }
            }
        }
    }

    private static (ContasBancariasService svc, RetryDb db, RetryRepo repo) CriarRetry()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new RetryDb(opts);
        db.Empresas.AddRange(Emp(1), Emp(2));
        db.SaveChanges();
        var mapper = new MapperConfiguration(c => c.AddProfile<ContasBancariasProfile>(), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        var repo = new RetryRepo(db);
        return (new ContasBancariasService(repo, new FakeUser(), mapper), db, repo);
    }

    [Fact]
    public async Task Retry_da_estrategia_no_Create_com_troca_de_padrao_cria_uma_conta_e_troca_uma_vez()
    {
        var (svc, db, repo) = CriarRetry();
        var id1 = await svc.CreateAsync(Dto("A", true), default);
        var antes = repo.Execucoes;
        db.FalharNaChamada = 2;   // 1a gravacao = ClearPadrao (commita a troca); 2a = a conta Added, que falha e fica rastreada

        var id2 = await svc.CreateAsync(Dto("B", true), default);

        Assert.Equal(antes + 2, repo.Execucoes);
        var contas = await db.ContaBancaria.AsNoTracking().ToListAsync();
        Assert.Equal(2, contas.Count);
        Assert.False(contas.Single(c => c.IdContaBancaria == id1).Padrao);
        Assert.True(contas.Single(c => c.IdContaBancaria == id2).Padrao);
        Assert.Equal(1, contas.Count(c => c.Padrao));
    }
}
