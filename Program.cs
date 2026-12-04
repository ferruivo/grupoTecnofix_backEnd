using Microsoft.AspNetCore.DataProtection;
﻿using AutoMapper;
using GrupoTecnofix_Api.Auth;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Mappings;
using GrupoTecnofix_Api.Utils;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using QuestPDF;
using QuestPDF.Infrastructure;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using AuthService = GrupoTecnofix_Api.Auth.AuthService;

var builder = WebApplication.CreateBuilder(args);

// QuestPDF license configuration to avoid runtime exception
QuestPDF.Settings.License = LicenseType.Community;

// GET /api/notas-fiscais/{id} devolve a entidade com navegações (nota -> eventos -> nota): sem isso a
// serialização falha com "object cycle" assim que a nota tem eventos.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles);

//builder.Services.AddDbContext<AppDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddDbContext<AppDbContext>(opt =>
{
    opt.UseSqlServer(builder.Configuration.GetConnectionString("Default"),
        sql =>
        {
            sql.CommandTimeout(120); // 120s
            sql.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorNumbersToAdd: null);
        });
});


builder.Services.AddHttpContextAccessor();

// Acbr integration client
builder.Services.AddHttpClient("AcbrApi", client =>
{
    var acbr = builder.Configuration.GetSection("AcbrApi");
    client.BaseAddress = new Uri(acbr["BaseUrl"] ?? "http://localhost:5001");
    client.DefaultRequestHeaders.Add("X-Api-Key", acbr["ApiKey"] ?? string.Empty);
});

// ===================== JWT =====================
var jwt = builder.Configuration.GetSection("Jwt");
var key = jwt["Key"]!;

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

// ===================== CORS =====================
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsDev", policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// ===================== Authorization =====================
// Policy base (você usa PermissionPolicyProvider/Handler para criar as policies por nome)
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Permission", policy =>
        policy.RequireAssertion(ctx =>
            ctx.User.Claims.Any(c => c.Type == "permission")));
});

// Helper: criar policy por permissão automaticamente
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, PermissionHandler>();

// ===================== DI =====================

builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IUsuariosRepository, UsuariosRepository>();
builder.Services.AddScoped<IUsuariosService, UsuariosService>();
builder.Services.AddScoped<ITransportadorasRepository, TransportadorasRepository>();
builder.Services.AddScoped<ITransportadorasService, TransportadorasService>();
builder.Services.AddScoped<IContasBancariasRepository, ContasBancariasRepository>();
builder.Services.AddScoped<IContasBancariasService, ContasBancariasService>();
builder.Services.AddScoped<ITitulosReceberRepository, TitulosReceberRepository>();
builder.Services.AddScoped<ITitulosReceberService, TitulosReceberService>();
builder.Services.AddScoped<GrupoTecnofix_Api.BLL.Cobranca.IProvedorCobranca, GrupoTecnofix_Api.BLL.Cobranca.Cnab400Itau>();
builder.Services.AddScoped<GrupoTecnofix_Api.BLL.Cobranca.ProvedorCobrancaFactory>();
builder.Services.AddScoped<GrupoTecnofix_Api.Data.Interface.IRemessasRepository, GrupoTecnofix_Api.Data.Repositories.RemessasRepository>();
builder.Services.AddScoped<GrupoTecnofix_Api.BLL.Interfaces.IRemessasService, GrupoTecnofix_Api.BLL.Services.RemessasService>();
builder.Services.AddScoped<GrupoTecnofix_Api.Data.Interface.IRetornosRepository, GrupoTecnofix_Api.Data.Repositories.RetornosRepository>();
builder.Services.AddScoped<GrupoTecnofix_Api.BLL.Interfaces.IRetornosService, GrupoTecnofix_Api.BLL.Services.RetornosService>();
builder.Services.AddScoped<GrupoTecnofix_Api.Data.Interface.IFluxoFinanceiroRepository, GrupoTecnofix_Api.Data.Repositories.FluxoFinanceiroRepository>();
builder.Services.AddScoped<GrupoTecnofix_Api.BLL.Interfaces.IFluxoFinanceiroService>(sp =>
    new GrupoTecnofix_Api.BLL.Financeiro.FluxoFinanceiroService(sp.GetRequiredService<GrupoTecnofix_Api.Data.Interface.IFluxoFinanceiroRepository>()));
builder.Services.AddScoped<ITitulosPagarRepository, TitulosPagarRepository>();
builder.Services.AddScoped<ITitulosPagarService, TitulosPagarService>();
builder.Services.AddScoped<GrupoTecnofix_Api.Data.Interface.IReceberGeradorRepository, GrupoTecnofix_Api.Data.Repositories.ReceberGeradorRepository>();
builder.Services.AddScoped<GrupoTecnofix_Api.BLL.Financeiro.IParcelasDaNotaService, GrupoTecnofix_Api.BLL.Financeiro.ParcelasDaNotaService>();
builder.Services.AddScoped<GrupoTecnofix_Api.BLL.Financeiro.ICobrancaNfeService, GrupoTecnofix_Api.BLL.Financeiro.CobrancaNfeService>();
builder.Services.AddScoped<GrupoTecnofix_Api.BLL.Financeiro.IReceberGeradorService, GrupoTecnofix_Api.BLL.Financeiro.ReceberGeradorService>();
builder.Services.AddScoped<GrupoTecnofix_Api.Data.Interface.IClientesDiaPagamentoRepository, GrupoTecnofix_Api.Data.Repositories.ClientesDiaPagamentoRepository>();
builder.Services.AddScoped<IClientesDiaPagamentoService, ClientesDiaPagamentoService>();
builder.Services.AddScoped<IPlanosContaRepository, PlanosContaRepository>();
builder.Services.AddScoped<IPlanosContaService, PlanosContaService>();
builder.Services.AddScoped<ITiposPagamentoRepository, TiposPagamentoRepository>();
builder.Services.AddScoped<ITiposPagamentoService, TiposPagamentoService>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IRelatoriosRepository, RelatoriosRepository>();
builder.Services.AddScoped<IRelatoriosService, RelatoriosService>();
builder.Services.AddScoped<IFechamentoNotaRepository, FechamentoNotaRepository>();
builder.Services.AddScoped<IFechamentoNotaService, FechamentoNotaService>();
builder.Services.AddScoped<IItensGrupoRepository, ItensGrupoRepository>();
builder.Services.AddScoped<IItensGrupoService, ItensGrupoService>();
builder.Services.AddScoped<IEstatisticasVendaRepository, EstatisticasVendaRepository>();
builder.Services.AddScoped<IEstatisticasVendaService, EstatisticasVendaService>();
builder.Services.AddScoped<IGraficosVendasRepository, GraficosVendasRepository>();
builder.Services.AddScoped<IGraficosVendasService, GraficosVendasService>();
builder.Services.AddScoped<IPrazoEntregaRepository, PrazoEntregaRepository>();
builder.Services.AddScoped<IPrazoEntregaService, PrazoEntregaService>();
builder.Services.AddScoped<IAtrasoFornecedorRepository, AtrasoFornecedorRepository>();
builder.Services.AddScoped<IAtrasoFornecedorService, AtrasoFornecedorService>();
builder.Services.AddScoped<IIqfRepository, IqfRepository>();
builder.Services.AddScoped<IIqfService, IqfService>();
builder.Services.AddScoped<ICertificadoQualidadeRepository, CertificadoQualidadeRepository>();
builder.Services.AddScoped<ICertificadoQualidadeService, CertificadoQualidadeService>();
builder.Services.AddScoped<IPendenciaVendasRepository, PendenciaVendasRepository>();
builder.Services.AddScoped<IPendenciaVendasService, PendenciaVendasService>();
builder.Services.AddScoped<IDevolucaoVendasRepository, DevolucaoVendasRepository>();
builder.Services.AddScoped<IDevolucaoVendasService, DevolucaoVendasService>();
builder.Services.AddScoped<IPendenciaComprasRepository, PendenciaComprasRepository>();
builder.Services.AddScoped<IPendenciaComprasService, PendenciaComprasService>();
builder.Services.AddScoped<ISaldoEstoqueRepository, SaldoEstoqueRepository>();
builder.Services.AddScoped<ISaldoEstoqueService, SaldoEstoqueService>();
builder.Services.AddScoped<IDevolucaoComprasRepository, DevolucaoComprasRepository>();
builder.Services.AddScoped<IDevolucaoComprasService, DevolucaoComprasService>();
builder.Services.AddScoped<IFaturamentoFornecedorRepository, FaturamentoFornecedorRepository>();
builder.Services.AddScoped<IFaturamentoFornecedorService, FaturamentoFornecedorService>();
builder.Services.AddScoped<IKardexVendaRepository, KardexVendaRepository>();
builder.Services.AddScoped<IKardexVendaService, KardexVendaService>();
builder.Services.AddScoped<IMovimentacaoEstoqueRepository, MovimentacaoEstoqueRepository>();
builder.Services.AddScoped<IMovimentacaoEstoqueService, MovimentacaoEstoqueService>();
builder.Services.AddScoped<IVendasSegmentoRepository, VendasSegmentoRepository>();
builder.Services.AddScoped<IVendasSegmentoService, VendasSegmentoService>();
builder.Services.AddScoped<IFaturamentoEstadoRepository, FaturamentoEstadoRepository>();
builder.Services.AddScoped<IFaturamentoEstadoService, FaturamentoEstadoService>();
builder.Services.AddScoped<IFaturamentoClienteRepository, FaturamentoClienteRepository>();
builder.Services.AddScoped<IFaturamentoClienteService, FaturamentoClienteService>();
builder.Services.AddScoped<IMarkupRepository, MarkupRepository>();
builder.Services.AddScoped<IMarkupService, MarkupService>();
builder.Services.AddScoped<IEstoqueValorizadoRepository, EstoqueValorizadoRepository>();
builder.Services.AddScoped<IEstoqueValorizadoService, EstoqueValorizadoService>();
builder.Services.AddScoped<IClientesLocalidadeRepository, ClientesLocalidadeRepository>();
builder.Services.AddScoped<IClientesLocalidadeService, ClientesLocalidadeService>();
builder.Services.AddScoped<IVendedoresRepository, VendedoresRepository>();
builder.Services.AddScoped<IVendedoresService, VendedoresService>();
builder.Services.AddScoped<IMunicipiosRepository, MunicipiosRepository>();
builder.Services.AddScoped<IMunicipiosService, MunicipiosService>();
builder.Services.AddScoped<IEmpresaRepository, EmpresaRepository>();
builder.Services.AddScoped<IEmpresaService, EmpresaService>();
builder.Services.AddScoped<IPerfisRepository, PerfisRepository>();
builder.Services.AddScoped<IUsuariosAclRepository, UsuariosAclRepository>();
builder.Services.AddScoped<IPerfisService, PerfisService>();
builder.Services.AddScoped<IUsuariosAclService, UsuariosAclService>();
builder.Services.AddScoped<IPermissoesRepository, PermissoesRepository>();
builder.Services.AddScoped<IPermissoesService, PermissoesService>();
builder.Services.AddScoped<IClientesService, ClientesService>();
builder.Services.AddScoped<IClientesRepository, ClientesRepository>();
builder.Services.AddScoped<ICondicoesPagamentoRepository, CondicoesPagamentoRepository>();
builder.Services.AddScoped<ICondicoesPagamentoService, CondicoesPagamentoService>();
builder.Services.AddScoped<IFornecedoresRepository, FornecedoresRepository>();
builder.Services.AddScoped<IFornecedoresService, FornecedoresService>();
builder.Services.AddScoped<IProdutosRepository, ProdutosRepository>();
builder.Services.AddScoped<IProdutosService, ProdutosService>();
builder.Services.AddScoped<IProdutosEspecificacoesRepository, ProdutosEspecificacoesRepository>();
builder.Services.AddScoped<IProdutosEspecificacoesService, ProdutosEspecificacoesService>();
builder.Services.AddScoped<IPrateleirasService, PrateleirasService>();
builder.Services.AddScoped<IPrateleirasRepository, PrateleirasRepository>();
builder.Services.AddScoped<IPedidoCompraRepository, PedidoCompraRepository>();
builder.Services.AddScoped<IPedidoCompraService, PedidoCompraService>();
builder.Services.AddScoped<IPedidoVendaRepository, PedidoVendaRepository>();
builder.Services.AddScoped<IPedidoVendaService, PedidoVendaService>();
builder.Services.AddScoped<IPdfService, PdfService>();
builder.Services.AddScoped<IRecebimentoService, RecebimentoService>();
builder.Services.AddScoped<IRecebimentoRepository, RecebimentoRepository>();
builder.Services.AddScoped<IEspecificacoesRepository, EspecificacoesRepository>();
builder.Services.AddScoped<IEspecificacoesService, EspecificacoesService>();
builder.Services.AddScoped<IProdutosEspecificacoesRepository, ProdutosEspecificacoesRepository>();
builder.Services.AddScoped<IProdutosEspecificacoesService, ProdutosEspecificacoesService>();
builder.Services.AddScoped<ILotesInspecoesRepository, LotesInspecoesRepository>();
builder.Services.AddScoped<ILotesInspecoesService, LotesInspecoesService>();
builder.Services.AddScoped<INaoConformidadeRepository, NaoConformidadeRepository>();
builder.Services.AddScoped<INaoConformidadeService, NaoConformidadeService>();
builder.Services.AddScoped<IInventarioRepository, InventarioRepository>();
builder.Services.AddScoped<IInventarioService, InventarioService>();
builder.Services.AddScoped<ILiberacaoPedidoService, LiberacaoPedidoService>();
builder.Services.AddScoped<ILiberacaoLoteRepository, LiberacaoLoteRepository>();
builder.Services.AddScoped<ISeparacaoRepository, SeparacaoRepository>();
builder.Services.AddScoped<ISeparacaoService, SeparacaoService>();
builder.Services.AddScoped<IParametroVendaService, ParametroVendaService>();
builder.Services.AddScoped<IAlocacaoMaterialsService, AlocacaoMaterialsService>();
builder.Services.AddScoped<IAlocacaoMaterialsRepository, AlocacaoMaterialsRepository>();
builder.Services.AddScoped<INotaFiscalRepository, NotaFiscalRepository>();
builder.Services.AddScoped<INotaFiscalService, NotaFiscalService>();
builder.Services.AddScoped<INotaFiscalCalculoService, NotaFiscalCalculoService>();
builder.Services.AddScoped<INotaFiscalPreviewService, NotaFiscalPreviewService>();
builder.Services.AddScoped<INotaFiscalPreviewRepository, NotaFiscalPreviewRepository>();
builder.Services.AddScoped<ITributacaoRepository, TributacaoRepository>();
builder.Services.AddScoped<ITributacaoService, TributacaoService>();
builder.Services.AddScoped<INotaFiscalPreviewService, NotaFiscalPreviewService>();
builder.Services.AddScoped<ICfopRepository, CfopRepository>();
builder.Services.AddScoped<ICfopService, CfopService>();
builder.Services.AddScoped<IConfiguracaoSmtpRepository, ConfiguracaoSmtpRepository>();
builder.Services.AddScoped<IConfiguracaoSmtpService, ConfiguracaoSmtpService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IPasswordResetService, PasswordResetService>();

// Data Protection: chaves persistidas em disco (pasta "keys/" do app) para sobreviver a reinício
builder.Services.AddDataProtection()
    .SetApplicationName("GrupoTecnofix_Api")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "keys")));

// Rate limit: esqueci-senha, 5 solicitações por IP a cada 15 min
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("esqueci-senha", http =>
        RateLimitPartition.GetFixedWindowLimiter(
            http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0
            }));
});
// ===================== AutoMapper =====================
builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddProfile<UsuariosProfile>();
    cfg.AddProfile<TransportadorasProfile>();
    cfg.AddProfile<ContasBancariasProfile>();
    cfg.AddProfile<TitulosReceberProfile>();
    cfg.AddProfile<TitulosPagarProfile>();
    cfg.AddProfile<PlanosContaProfile>();
    cfg.AddProfile<TiposPagamentoProfile>();
    cfg.AddProfile<VendedoresProfile>();
    cfg.AddProfile<EmpresaProfile>();
    cfg.AddProfile<PerfisProfile>();
    cfg.AddProfile<MunicipioProfile>();
    cfg.AddProfile<ClienteProfile>();
    cfg.AddProfile<TipoDocumentoProfile>();
    cfg.AddProfile<CondicaoPagamentoProfile>();
    cfg.AddProfile<FornecedoresProfile>();
    cfg.AddProfile<ProdutosProfile>();
    cfg.AddProfile<PrecoVendaProfile>();
    cfg.AddProfile<PrecoCompraProfile>();
    cfg.AddProfile<ProdutoKitItenProfile>();
    cfg.AddProfile<PedidoCompraProfile>();
    cfg.AddProfile<PedidoVendaProfile>();
    cfg.AddProfile<EspecificacoesProfile>();
    cfg.AddProfile<LotesInspecoesProfile>();
    cfg.AddProfile<NaoConformidadeProfile>();
    cfg.AddProfile<NotaFiscalProfile>();

});

// ===================== Swagger =====================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "GrupoTecnofix API",
        Version = "v1"
    });

    // 🔐 Bearer JWT
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Informe: Bearer {seu_token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ===================== Seed =====================
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbSeed.SeedAsync(db);
}

// ===================== Pipeline =====================
//if (app.Environment.IsDevelopment())
//{
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("v1/swagger.json", "GrupoTecnofix API v1"); // <- sem barra no começo
    c.RoutePrefix = "swagger";
});
//}

app.UseExceptionHandler(appError =>
{
    appError.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;

        context.Response.ContentType = "application/json";

        if (exception is ConflictException)
        {
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await context.Response.WriteAsJsonAsync(new
            {
                message = exception.Message
            });
            return;
        }
        if (exception is UnprocessableEntityException)
        {
            context.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            await context.Response.WriteAsJsonAsync(new { message = exception.Message });
            return;
        }
        if (exception is BadRequestException)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { message = exception.Message });
            return;
        }
        if (exception is KeyNotFoundException)
        {
            context.Response.StatusCode = StatusCodes.Status204NoContent;
            await context.Response.WriteAsJsonAsync(new
            {
                message = exception.Message
            });
            return;
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new
        {
            message = "Erro interno."
        });
    });
});

app.UseHttpsRedirection();

app.UseCors("CorsDev");

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
