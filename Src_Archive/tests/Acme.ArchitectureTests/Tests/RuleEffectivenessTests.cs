using Acme.ArchitectureTests.Architecture;
using Acme.ArchitectureTests.Rules;

namespace Acme.ArchitectureTests.Tests;

/// <summary>
/// Proves each rule can actually fail.
/// <para>
/// Every test here asserts that a rule reports violations when pointed at the
/// deliberately broken <c>Violations.Fixture</c> assembly. A rule that cannot
/// be shown to fail is indistinguishable from a rule that does nothing, and
/// those are what erode trust in an architecture suite.
/// </para>
/// <para>
/// These tests are also the early-warning system for an ArchUnitNET upgrade:
/// if a fluent predicate changes meaning between versions, this file goes red
/// instead of the production rules going quietly green.
/// </para>
/// </summary>
[Trait("Category", "Architecture")]
[Trait("Tier", "Blocking")]
public sealed class RuleEffectivenessTests
{
    private static readonly ServiceSlice Shipping = new("Violations", "Shipping");
    private static readonly ServiceSlice Billing = new("Violations", "Billing");

    private static void AssertDetectsViolation(ArchUnitNET.Fluent.IArchRule rule)
    {
        Assert.False(
            rule.HasNoViolations(ServiceArchitecture.Violations),
            $"Rule did not detect the planted violation, so it is not actually " +
            $"enforcing anything: {rule.Description}");
    }

    [Fact]
    public void Detects_a_service_reaching_into_another_services_internals() =>
        AssertDetectsViolation(
            MicroserviceRules.ServiceMustNotTouchAnotherServicesInternals(Shipping, Billing));

    [Fact]
    public void Detects_a_contract_leaking_domain_types() =>
        AssertDetectsViolation(MicroserviceRules.ContractsMustNotLeakInternals(Billing));

    [Fact]
    public void Detects_a_domain_depending_on_persistence() =>
        AssertDetectsViolation(MicroserviceRules.DomainMustBeInfrastructureIgnorant(Shipping));

    [Fact]
    public void Detects_application_depending_on_infrastructure() =>
        AssertDetectsViolation(
            MicroserviceRules.ApplicationMustNotDependOnInfrastructure(Shipping));

    [Fact]
    public void Detects_a_DbContext_outside_infrastructure() =>
        AssertDetectsViolation(MicroserviceRules.DbContextMustLiveInInfrastructure(Shipping));

    [Fact]
    public void Detects_persistence_used_outside_infrastructure() =>
        AssertDetectsViolation(MicroserviceRules.OnlyInfrastructureMayUsePersistence(Shipping));

    [Fact]
    public void Detects_an_integration_event_outside_contracts() =>
        AssertDetectsViolation(MicroserviceRules.IntegrationEventsLiveInContracts(Shipping));

    [Fact]
    public void Detects_a_mutable_integration_event() =>
        AssertDetectsViolation(MicroserviceRules.IntegrationEventsAreImmutable(Billing));

    [Fact]
    public void Detects_an_async_method_missing_the_Async_suffix() =>
        AssertDetectsViolation(MicroserviceRules.AsyncMethodsAreNamedAsync(Shipping));

    [Fact]
    public void Detects_console_logging() =>
        AssertDetectsViolation(MicroserviceRules.NoConsoleLogging(Shipping));

    [Fact]
    public void Detects_direct_HttpClient_construction() =>
        AssertDetectsViolation(MicroserviceRules.NoDirectHttpClientConstruction(Shipping));

    [Fact]
    public void Detects_broken_cryptography() =>
        AssertDetectsViolation(MicroserviceRules.NoBrokenCryptography(Shipping));
}
