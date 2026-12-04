
using Microsoft.EntityFrameworkCore;
using PayFlow.Infrastructure.Data;
using PayFlow.Application.Interfaces;
using PayFlow.Application.Services;
using PayFlow.Infrastructure.Repositories;
using System.Net.Http.Headers;
using PayFlow.Infrastructure.Gateways;
using PayFlow.API.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=payflow.db";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddHttpClient<IPaymentGateway, PaymentGateway>(
    (serviceProvider, client) =>
    {
        var configuration =
            serviceProvider.GetRequiredService<IConfiguration>();

        var token = configuration["Gateway:Token"];

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException(
                "Token do gateway não configurado."
            );
        }

        client.BaseAddress = new Uri(
            "https://www.juntosefaz.com.br/gateway/api/v1/"
        );

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        client.Timeout = TimeSpan.FromSeconds(30);
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseStatusCodePages(async statusCodeContext =>
{
    var response = statusCodeContext.HttpContext.Response;

    response.ContentType = "application/problem+json";

    var title = response.StatusCode switch
    {
        404 => "Recurso não encontrado",
        405 => "Método HTTP não permitido",
        _ => "Erro na requisição"
    };

    var detail = response.StatusCode switch
    {
        404 => "A rota ou o recurso solicitado não foi encontrado.",
        405 => "O método HTTP utilizado não é permitido para esta rota.",
        _ => "A solicitação não pôde ser processada."
    };

    await response.WriteAsJsonAsync(new
    {
        type = "about:blank",
        title,
        status = response.StatusCode,
        detail,
        traceId = statusCodeContext.HttpContext.TraceIdentifier
    });
});

app.MapControllers();

app.Run();
