using System.Collections.Concurrent;
using System.Net;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using PaymentGateway.Api.Application;
using PaymentGateway.Api.Infrastructure.Bank;

namespace PaymentGateway.Api.Tests.Integration;

public class CardDataLoggingTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string CardNumber = "2222405343248877";
    private const string Cvv = "9721";

    // GUIDs, request ids, trace ids and timings could contain the CVV's digits by chance.
    private static readonly Regex RandomTokens = new(
        @"[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}|\b0H[0-9A-Z]{11}\b|\b[0-9a-f]{16,32}\b|\d+\.\d+");

    private static readonly int ExpiryYear = DateTime.UtcNow.Year + 1;

    private readonly CapturingLoggerProvider _logs = new();

    [Fact]
    public async Task NoLogLineContainsTheCardNumberOrCvv_ForAnyOutcome()
    {
        string valid = Request("GBP", "100");
        await PostAsync(HttpStatusCode.OK, $$"""{ "authorized": true, "authorization_code": "{{Guid.NewGuid()}}" }""", valid);
        await PostAsync(HttpStatusCode.OK, """{ "authorized": false, "authorization_code": "" }""", valid);
        await PostAsync(HttpStatusCode.ServiceUnavailable, "{}", valid);
        await PostAsync(HttpStatusCode.BadRequest, "{}", valid);
        await PostAsync(HttpStatusCode.OK, "{}", Request("JPY", "100"));
        await PostAsync(HttpStatusCode.OK, "{}", Request("GBP", "\"100\""));

        Assert.Contains(_logs.Lines, line => line.Contains("card ending 8877"));
        Assert.All(_logs.Lines, line =>
        {
            Assert.DoesNotContain(CardNumber, line);
            Assert.DoesNotContain(Cvv, RandomTokens.Replace(line, "#"));
        });
    }

    private async Task PostAsync(HttpStatusCode bankStatus, string bankBody, string request)
    {
        StubHttpMessageHandler bank = StubHttpMessageHandler.Returning(bankStatus, bankBody);
        HttpClient client = factory
            .WithWebHostBuilder(builder => builder
                .ConfigureLogging(logging => logging
                    .AddProvider(_logs)
                    .AddFilter<CapturingLoggerProvider>(null, LogLevel.Trace))
                .ConfigureTestServices(services =>
                    services.AddHttpClient<IAcquiringBank, AcquiringBankClient>().ConfigurePrimaryHttpMessageHandler(() => bank)))
            .CreateClient();

        await client.PostAsync("/api/payments", RawJson.Content(request));
    }

    private static string Request(string currency, string amount)
    {
        return $$"""
            {
              "cardNumber": "{{CardNumber}}",
              "expiryMonth": 4,
              "expiryYear": {{ExpiryYear}},
              "currency": "{{currency}}",
              "amount": {{amount}},
              "cvv": "{{Cvv}}"
            }
            """;
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentQueue<string> _lines = new();

        public IEnumerable<string> Lines => _lines;

        public ILogger CreateLogger(string categoryName)
        {
            return new CapturingLogger(categoryName, _lines);
        }

        public void Dispose()
        {
        }
    }

    private sealed class CapturingLogger(string category, ConcurrentQueue<string> lines) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            lines.Enqueue($"{category} scope {Describe(state)}");
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lines.Enqueue($"{category} {formatter(state, exception)} {Describe(state)} {exception}");
        }

        private static string Describe(object? state)
        {
            return state is IEnumerable<KeyValuePair<string, object?>> values
                ? string.Join(", ", values.Select(value => $"{value.Key}={value.Value}"))
                : state?.ToString() ?? "";
        }
    }
}