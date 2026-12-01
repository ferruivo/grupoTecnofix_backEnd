using AcbrApi_integration;
using AcbrApi_integration.Interfaces;
using AcbrApi_integration.Models;
using AcbrApi_integration.Services;
using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<AcbrApiOptions>(
    builder.Configuration.GetSection("AcbrApi"));

builder.Services.AddHttpClient<IAcbrAuthService, AcbrAuthService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddHttpClient<IAcbrNfeService, AcbrNfeService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});

var app = builder.Build();

// Erros da NFE API / integração viram respostas HTTP com o status real (e não mais 500 genérico).
app.UseExceptionHandler(appError =>
{
    appError.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;

        int status;
        object body;

        switch (exception)
        {
            case AcbrApiException acbr:
                // 5xx da NFE API chega ao ERP como 502 (falha do upstream); demais status são repassados.
                status = acbr.StatusCode >= 500 ? StatusCodes.Status502BadGateway : acbr.StatusCode;
                body = new { message = acbr.Message, status = acbr.StatusCode, retry_after = acbr.RetryAfterSeconds, error = acbr.Body };
                if (acbr.RetryAfterSeconds.HasValue)
                    context.Response.Headers["Retry-After"] = acbr.RetryAfterSeconds.Value.ToString();
                break;
            case TaskCanceledException when !context.RequestAborted.IsCancellationRequested:
                status = StatusCodes.Status504GatewayTimeout;
                body = new { message = "Tempo esgotado ao comunicar com a NFE API." };
                break;
            case HttpRequestException:
                status = StatusCodes.Status502BadGateway;
                body = new { message = "Falha de comunicação com a NFE API." };
                break;
            default:
                status = StatusCodes.Status500InternalServerError;
                body = new { message = "Erro interno na integração com a NFE API." };
                break;
        }

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(body);
    });
});

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

app.MapControllers();

app.Run();