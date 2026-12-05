namespace PaymentGateway.Api.Tests;

internal sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public static FixedTimeProvider On(int year, int month, int day)
    {
        return new FixedTimeProvider(new DateTimeOffset(year, month, day, 12, 0, 0, TimeSpan.Zero));
    }

    public override DateTimeOffset GetUtcNow()
    {
        return utcNow;
    }
}