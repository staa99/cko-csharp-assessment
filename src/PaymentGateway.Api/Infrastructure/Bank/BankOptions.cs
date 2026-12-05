using System.ComponentModel.DataAnnotations;

namespace PaymentGateway.Api.Infrastructure.Bank;

public sealed class BankOptions
{
    public const string SectionName = "AcquiringBank";

    [Required]
    public Uri? BaseAddress { get; init; }

    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(10);
}