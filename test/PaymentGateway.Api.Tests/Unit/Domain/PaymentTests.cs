using System.Reflection;

using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Tests.Unit.Domain;

public class PaymentTests
{
    [Fact]
    public void Create_StartsPendingAndKeepsOnlyTheLast4()
    {
        Guid id = Guid.NewGuid();
        CardPayment card = TestData.CardPayment();

        PendingPayment payment = PendingPayment.Create(id, card);

        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(new PaymentDetails(id, card.CardNumber.Reveal()[^4..], card.Expiry, card.Amount), payment.Details);
    }

    [Fact]
    public void Pending_CanBeAuthorized()
    {
        PendingPayment pending = TestData.PendingPayment();
        AuthorizationCode authorizationCode = TestData.AuthorizationCode();

        AuthorizedPayment authorized = pending.Authorize(authorizationCode);

        Assert.Equal(PaymentStatus.Authorized, authorized.Status);
        Assert.Equal(authorizationCode, authorized.AuthorizationCode);
        Assert.Equal(pending.Details, authorized.Details);
    }

    // Transitions are methods on their legal source states, so this pins the state machine.
    [Fact]
    public void Lifecycle_MatchesTheSpecifiedStateMachine()
    {
        Dictionary<Type, Type[]> expected = new()
        {
            [typeof(PendingPayment)] = [typeof(AuthorizedPayment), typeof(DeclinedPayment), typeof(UnknownPayment)],
            [typeof(UnknownPayment)] = [typeof(AuthorizedPayment), typeof(DeclinedPayment)],
            [typeof(AuthorizedPayment)] = [],
            [typeof(DeclinedPayment)] = [],
        };

        Type[] stateTypes = typeof(Payment).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(Payment)) && !type.IsAbstract)
            .ToArray();

        Assert.Equal(expected.Keys.OrderBy(type => type.Name), stateTypes.OrderBy(type => type.Name));

        foreach (Type stateType in stateTypes)
        {
            IEnumerable<Type> reachable = stateType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(method => !method.Name.StartsWith('<') && method.ReturnType.IsSubclassOf(typeof(Payment)))
                .Select(method => method.ReturnType)
                .Distinct()
                .OrderBy(type => type.Name);

            Assert.Equal(expected[stateType].OrderBy(type => type.Name), reachable);
        }
    }
}