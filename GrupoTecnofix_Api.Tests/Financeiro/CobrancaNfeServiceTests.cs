using GrupoTecnofix_Api.BLL.Financeiro;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Financeiro;

public class CobrancaNfeServiceTests
{
    private sealed class FakeUser : ICurrentUserService
    {
        public int GetUsuarioLogadoId() => 7;
    }

    private sealed class TestDb : AppDbContext
    {
        public TestDb(DbContextOptions<AppDbContext> o) : base(o) { }
        public override Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            foreach (var e in ChangeTracker.Entries<ParcelaReceber>().Where(e => e.State == EntityState.Added && e.Entity.RowVersion == null!))
                e.Entity.RowVersion = new byte[8];
            return base.SaveChangesAsync(ct);
        }
    }

    private static readonly DateOnly Emissao = new(2026, 12, 2);

    private static TestDb Db()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new TestDb(opts);
        db.Empresas.Add(new Empresa { IdEmpresa = 1, Bairro = "b", Cep = "0", Cnpj = "0", Endereco = "e", NomeFantasia = "f", RazaoSocial = "r", Regime = "1" });
        db.Clientes.Add(new Cliente { IdCliente = 1, Nome = "Cliente Um", Fantasia = "f", Contato = "c", Email = "e", Cep = "0", Endereco = "e", Bairro = "b" });
        db.Cfops.Add(new Cfop { IdCfop = 10, Cfop1 = "5102", Descricao = "Venda", TipoOperacao = "S", Venda = "S", DataCadastro = DateTime.Now });
        db.Cfops.Add(new Cfop { IdCfop = 11, Cfop1 = "5949", Descricao = "Outras", TipoOperacao = "S", Venda = "N", DataCadastro = DateTime.Now });
        db.Cfops.Add(new Cfop { IdCfop = 12, Cfop1 = "5921", Descricao = "Vasilhame", TipoOperacao = "S", Venda = "S", DataCadastro = DateTime.Now });
        db.Condicoespagamentos.Add(new Condicoespagamento { IdCondicoespagamento = 1, Descricao = "30/60/90", Venc01 = "30", Venc02 = "60", Venc03 = "90", Forames = "N" });
        db.Condicoespagamentos.Add(new Condicoespagamento { IdCondicoespagamento = 2, Descricao = "vazia", Venc01 = "" });
        db.ContaBancaria.Add(new ContaBancarium
        {
            IdContaBancaria = 1, IdEmpresa = 1, Descricao = "Itau", CodigoBanco = "341", Agencia = "1", Conta = "1",
            Provedor = "CNAB400_ITAU", EstrategiaNossoNumero = "NF_PARCELA", Padrao = true, Ativo = true, DataCadastro = DateTime.Now
        });
        db.SaveChanges();
        return db;
    }

    private static NotaFiscal Nota(TestDb db, long id = 100, int cfop = 10, int? cond = 1, decimal total = 100m)
    {
        var n = new NotaFiscal
        {
            IdNotaFiscal = id, NumeroNota = 4321, Serie = 1, Modelo = "55", TipoMovimento = "SAIDA", TipoOperacao = "VENDA",
            DataEmissao = Emissao, IdDestinatario = 1, TipoDestinatario = "C", IdPagamento = cond, IdNaturezaOperacao = cfop,
            Status = "AUTORIZADA", ValorNota = total, UsuarioEmissao = "7", DataCadastro = DateTime.Now
        };
        db.NotaFiscals.Add(n);
        db.SaveChanges();
        return n;
    }

    private static CobrancaNfeService Svc(TestDb db)
    {
        var repo = new ReceberGeradorRepository(db);
        return new CobrancaNfeService(repo, new ParcelasDaNotaService(repo));
    }

    [Fact]
    public async Task Venda_com_condicao_gera_cobr_com_as_parcelas_da_fonte_unica()
    {
        var db = Db();
        var nota = Nota(db);

        var r = await Svc(db).MontarAsync(nota, 100m, 0m, false);

        Assert.Equal(new[] { "001", "002", "003" }, r.Cobr!.dup.Select(d => d.nDup));
        Assert.Equal(100m, r.Cobr.dup.Sum(d => d.vDup));
        Assert.Equal("15", r.Pag.detPag[0].tPag);
        Assert.Equal(1, r.Pag.detPag[0].indPag);
    }

    [Fact]
    public async Task Suframa_deson_positivo_usa_fat_com_desconto()
    {
        var db = Db();
        var nota = Nota(db, total: 930m);

        var r = await Svc(db).MontarAsync(nota, 930m, 70m, true);

        Assert.Equal(1000m, r.Cobr!.fat.vOrig);
        Assert.Equal(70m, r.Cobr.fat.vDesc);
        Assert.Equal(930m, r.Cobr.fat.vLiq);
        Assert.Equal(930m, r.Cobr.dup.Sum(d => d.vDup));
    }

    [Fact]
    public async Task Natureza_nao_venda_nao_gera_cobr_nem_exige_condicao()
    {
        var db = Db();
        var nota = Nota(db, cfop: 11, cond: null);

        var r = await Svc(db).MontarAsync(nota, 100m, 0m, false);

        Assert.Null(r.Cobr);
        Assert.Equal("15", r.Pag.detPag[0].tPag); // 5949 nao esta na lista de tPag 90
    }

    [Fact]
    public async Task Cfop_5921_com_venda_S_gera_tPag_90_e_cobr()
    {
        var db = Db();
        var nota = Nota(db, cfop: 12);

        var r = await Svc(db).MontarAsync(nota, 100m, 0m, false);

        Assert.Equal("90", r.Pag.detPag[0].tPag);
        Assert.NotNull(r.Cobr);
    }

    [Theory]
    [InlineData(null)]   // NF sem condicao
    [InlineData(2)]      // Venc01 vazio
    [InlineData(99)]     // condicao inexistente
    public async Task Venda_sem_parcelas_possiveis_lanca_BadRequest_antes_da_SEFAZ(int? cond)
    {
        var db = Db();
        var nota = Nota(db, cond: cond);

        var ex = await Assert.ThrowsAsync<BadRequestException>(() => Svc(db).MontarAsync(nota, 100m, 0m, false));
        Assert.StartsWith("Condição de pagamento inválida", ex.Message);
    }

    [Fact]
    public async Task Natureza_inexistente_em_NF_de_saida_lanca_BadRequest()
    {
        var db = Db();
        var nota = Nota(db, cfop: 999);

        await Assert.ThrowsAsync<BadRequestException>(() => Svc(db).MontarAsync(nota, 100m, 0m, false));
    }

    [Fact]
    public async Task Natureza_inexistente_em_NF_que_nao_e_saida_nao_bloqueia_e_nao_gera_cobr()
    {
        var db = Db();
        var nota = Nota(db, cfop: 999);
        nota.TipoMovimento = "ENTRADA";

        var r = await Svc(db).MontarAsync(nota, 100m, 0m, false);

        Assert.Null(r.Cobr);
        Assert.Equal("15", r.Pag.detPag[0].tPag);
    }

    [Fact]
    public async Task Flag_suframa_explicito_sem_deson_gera_fat_sem_desconto()
    {
        var db = Db();
        var nota = Nota(db);

        var r = await Svc(db).MontarAsync(nota, 100m, 0m, true);

        Assert.Equal(100m, r.Cobr!.fat.vOrig);
        Assert.Equal(0m, r.Cobr.fat.vDesc);
    }

    [Fact]
    public async Task Finalidade_devolucao_gera_tPag_90()
    {
        var db = Db();
        var nota = Nota(db);
        nota.Finalidade = 4;

        var r = await Svc(db).MontarAsync(nota, 100m, 0m, false);

        Assert.Equal("90", r.Pag.detPag[0].tPag);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(1010)] // total com reforma (vNFTot == ValorNota): receber e cobr/dup iguais
    public async Task Fonte_unica_gerador_e_cobranca_produzem_as_mesmas_parcelas(int totalNf)
    {
        var db = Db();
        Nota(db, total: totalNf);
        var user = new FakeUser();
        var mapper = new AutoMapper.MapperConfiguration(c => c.AddProfile<GrupoTecnofix_Api.Mappings.ContasBancariasProfile>(), NullLoggerFactory.Instance).CreateMapper();
        var contas = new ContasBancariasService(new ContasBancariasRepository(db), user, mapper);
        var repo = new ReceberGeradorRepository(db);
        var parcelas = new ParcelasDaNotaService(repo);
        var gerador = new ReceberGeradorService(repo, contas, user, parcelas, NullLogger<ReceberGeradorService>.Instance);

        var gerou = await gerador.GerarDaNotaAsync(100);
        Assert.True(gerou.Gerou);
        var recebidas = await db.ParcelaRecebers.AsNoTracking().OrderBy(p => p.Numero).ToListAsync();

        var nota = await db.NotaFiscals.AsNoTracking().SingleAsync();
        var r = await new CobrancaNfeService(repo, parcelas).MontarAsync(nota, nota.ValorNota, 0m, false);

        Assert.Equal(recebidas.Select(p => p.ValorOriginal), r.Cobr!.dup.Select(d => d.vDup));
        Assert.Equal(recebidas.Select(p => p.VencimentoOriginal), r.Cobr.dup.Select(d => d.dVenc));
        Assert.Equal(recebidas.Select(p => (int)p.Numero), r.Cobr.dup.Select(d => int.Parse(d.nDup)));
    }
}
