using AuthGateway.Bff.Sample;
using AuthGateway.Poc.ConsumerSample;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AuthGateway.Poc.Tests;

// Compiled consumer sample contract tests (item 10F invariants).
// Candidate signatures only: these tests prove hook semantics, not a frozen API.
[TestClass]
public sealed class ConsumerSampleHookTests
{
    private const string Issuer = "https://localhost:7001/";

    private sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static SampleConsumerIdentityStore CreateStore(TimeProvider? timeProvider = null)
    {
        var store = new SampleConsumerIdentityStore(timeProvider ?? TimeProvider.System);
        store.SeedKnownIdentity(Issuer);
        return store;
    }

    private static AuthGatewayExternalIdentity Identity(
        string subject,
        string? email = null,
        string sid = "op-session-1") =>
        new(Issuer, subject, email, sid);

    [TestMethod]
    public async Task Provisioning_KnownIdentity_ResolvesSeededLocalUser()
    {
        var store = CreateStore();

        var resolution = await store.ResolveAsync(
            Identity(SampleConsumerIdentityStore.SeededSubject), CancellationToken.None);

        Assert.IsTrue(resolution.IsAllowed);
        Assert.AreEqual(SampleConsumerIdentityStore.SeededLocalUserId, resolution.LocalUserId);
    }

    [TestMethod]
    public async Task Provisioning_NewIdentity_CreatesLocalUser()
    {
        var store = CreateStore();

        var resolution = await store.ResolveAsync(
            Identity("new-subject", "new@example.test"), CancellationToken.None);

        Assert.IsTrue(resolution.IsAllowed);
        Assert.IsFalse(string.IsNullOrWhiteSpace(resolution.LocalUserId));
    }

    [TestMethod]
    public async Task Provisioning_DeniedIdentity_NoLocalUserIssued()
    {
        var store = CreateStore();

        var resolution = await store.ResolveAsync(
            Identity("denied-subject"), CancellationToken.None);

        // Denial is what OnTokenValidated turns into context.Fail(...)
        // before any ticket is persisted or cookie is issued.
        Assert.IsFalse(resolution.IsAllowed);
        Assert.IsNull(resolution.LocalUserId);
        Assert.AreEqual("access-denied", resolution.DenialCode);
    }

    [TestMethod]
    public async Task Provisioning_EmailMatch_NeverLinksAndRequiresExplicitLinking()
    {
        var store = CreateStore();

        var resolution = await store.ResolveAsync(
            Identity("unknown-subject", SampleConsumerIdentityStore.SeededEmail),
            CancellationToken.None);

        Assert.IsFalse(resolution.IsAllowed);
        Assert.AreEqual("explicit-link-required", resolution.DenialCode);

        // The email match created no link: resolving again still denies.
        var again = await store.ResolveAsync(
            Identity("unknown-subject", SampleConsumerIdentityStore.SeededEmail),
            CancellationToken.None);
        Assert.IsFalse(again.IsAllowed);
    }

    [TestMethod]
    public async Task Linking_ExplicitTransaction_LinksToOriginalLocalUser()
    {
        var store = CreateStore();
        var binding = new AccountLinkBinding(
            SampleConsumerIdentityStore.SeededLocalUserId, "op-session-1");
        var transaction = await store.BeginAsync(binding, CancellationToken.None);

        var outcome = await store.CompleteAsync(
            transaction.Token,
            binding,
            Identity("second-subject", SampleConsumerIdentityStore.SeededEmail, "op-session-2"),
            CancellationToken.None);

        Assert.AreEqual(AccountLinkOutcome.Linked, outcome);

        // The newly linked identity now resolves to the original local user;
        // completion itself issued no session for the linked identity.
        var resolution = await store.ResolveAsync(
            Identity("second-subject"), CancellationToken.None);
        Assert.IsTrue(resolution.IsAllowed);
        Assert.AreEqual(SampleConsumerIdentityStore.SeededLocalUserId, resolution.LocalUserId);
    }

    [TestMethod]
    public async Task Linking_Replay_FailsClosed()
    {
        var store = CreateStore();
        var binding = new AccountLinkBinding(
            SampleConsumerIdentityStore.SeededLocalUserId, "op-session-1");
        var transaction = await store.BeginAsync(binding, CancellationToken.None);
        await store.CompleteAsync(
            transaction.Token, binding, Identity("second-subject"), CancellationToken.None);

        var replay = await store.CompleteAsync(
            transaction.Token, binding, Identity("third-subject"), CancellationToken.None);

        Assert.AreEqual(AccountLinkOutcome.UnknownOrReplayedTransaction, replay);
    }

    [TestMethod]
    public async Task Linking_SessionMismatch_FailsClosedAndConsumesTransaction()
    {
        var store = CreateStore();
        var binding = new AccountLinkBinding(
            SampleConsumerIdentityStore.SeededLocalUserId, "op-session-1");
        var transaction = await store.BeginAsync(binding, CancellationToken.None);
        var otherSession = binding with { ProviderSessionId = "op-session-other" };

        var outcome = await store.CompleteAsync(
            transaction.Token, otherSession, Identity("second-subject"), CancellationToken.None);
        Assert.AreEqual(AccountLinkOutcome.SessionMismatch, outcome);

        var retry = await store.CompleteAsync(
            transaction.Token, binding, Identity("second-subject"), CancellationToken.None);
        Assert.AreEqual(AccountLinkOutcome.UnknownOrReplayedTransaction, retry);
    }

    [TestMethod]
    public async Task Linking_ExpiredTransaction_FailsClosed()
    {
        var time = new MutableTimeProvider(DateTimeOffset.UtcNow);
        var store = CreateStore(time);
        var binding = new AccountLinkBinding(
            SampleConsumerIdentityStore.SeededLocalUserId, "op-session-1");
        var transaction = await store.BeginAsync(binding, CancellationToken.None);
        time.Now = transaction.ExpiresAt.AddSeconds(1);

        var outcome = await store.CompleteAsync(
            transaction.Token, binding, Identity("second-subject"), CancellationToken.None);

        Assert.AreEqual(AccountLinkOutcome.ExpiredTransaction, outcome);
    }

    [TestMethod]
    public async Task Linking_IdentityLinkedToAnotherUser_IsRejected()
    {
        var store = CreateStore();
        var other = await store.ResolveAsync(
            Identity("other-subject", "other@example.test"), CancellationToken.None);
        var binding = new AccountLinkBinding(
            SampleConsumerIdentityStore.SeededLocalUserId, "op-session-1");
        var transaction = await store.BeginAsync(binding, CancellationToken.None);

        var outcome = await store.CompleteAsync(
            transaction.Token, binding, Identity("other-subject"), CancellationToken.None);

        Assert.IsTrue(other.IsAllowed);
        Assert.AreEqual(AccountLinkOutcome.IdentityAlreadyLinked, outcome);
    }

    [TestMethod]
    public void SessionDto_CarriesNoTokensClaimsRolesOrPermissions()
    {
        var properties = typeof(AuthGatewayBffSessionDto)
            .GetProperties()
            .Select(property => property.Name)
            .ToArray();

        CollectionAssert.AreEquivalent(
            new[] { "Authenticated", "LocalUserId", "DisplayName" }, properties);
    }

    [TestMethod]
    public void Options_ProductionWithoutSecret_FailsClosed()
    {
        var options = new AuthGatewayBffOptions
        {
            Authority = "https://auth.example.test/",
            ClientId = "consumer-bff",
            ClientSecret = string.Empty
        };

        Assert.ThrowsException<InvalidOperationException>(() => options.Validate(isDevelopment: false));
    }
}
