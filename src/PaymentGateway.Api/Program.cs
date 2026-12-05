using System.Text.Json.Serialization;

using FluentValidation;

using Microsoft.Extensions.Options;

using PaymentGateway.Api.Application;
using PaymentGateway.Api.Http.Contracts;
using PaymentGateway.Api.Http.Validation;
using PaymentGateway.Api.Infrastructure.Bank;
using PaymentGateway.Api.Infrastructure.Persistence;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IValidator<PostPaymentRequest>, PostPaymentRequestValidator>();
builder.Services.AddSingleton<IPaymentsRepository, InMemoryPaymentsRepository>();
builder.Services.AddScoped<PaymentProcessor>();

builder.Services.AddOptions<BankOptions>()
    .Bind(builder.Configuration.GetSection(BankOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddHttpClient<IAcquiringBank, AcquiringBankClient>((services, client) =>
{
    BankOptions options = services.GetRequiredService<IOptions<BankOptions>>().Value;
    client.BaseAddress = options.BaseAddress;
    client.Timeout = options.Timeout;
});

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program;