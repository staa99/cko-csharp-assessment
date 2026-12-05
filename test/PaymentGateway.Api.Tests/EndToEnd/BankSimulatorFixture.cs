using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using PaymentGateway.Api.Infrastructure.Bank;

namespace PaymentGateway.Api.Tests.EndToEnd;

public sealed class BankSimulatorFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        Uri simulator = Services.GetRequiredService<IOptions<BankOptions>>().Value.BaseAddress!;
        using HttpClient client = new() { BaseAddress = simulator };
        try
        {
            await client.GetAsync("/");
        }
        catch (HttpRequestException exception)
        {
            throw new InvalidOperationException(
                $"The bank simulator is not reachable at {simulator}. Start it with `docker compose up -d`, " +
                "or exclude these tests with `dotnet test --filter Category!=E2E`.", exception);
        }
    }

    Task IAsyncLifetime.DisposeAsync()
    {
        return Task.CompletedTask;
    }
}