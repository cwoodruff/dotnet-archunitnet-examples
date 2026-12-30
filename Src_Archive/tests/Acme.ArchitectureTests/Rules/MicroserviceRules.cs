using Acme.ArchitectureTests.Architecture;
using ArchUnitNET.Fluent;
using ArchUnitNET.Fluent.Slices;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Acme.ArchitectureTests.Rules;

/// <summary>
/// The rule catalog, expressed as reusable factories rather than inline tests.
/// <para>
/// Every rule takes the service(s) it applies to as a parameter. That is what
/// lets the same rule be asserted against the real services and against the
/// deliberately broken fixture — which is how we prove a rule actually detects
/// anything. A rule that has never been seen to fail is not evidence of health.
/// </para>
/// <para>
/// Rules are grouped by the microservice property they protect, following
/// <see href="https://learn.microsoft.com/dotnet/architecture/microservices/architect-microservice-container-applications/microservices-architecture"/>:
/// autonomy, independent deployability, data sovereignty, and explicit contracts.
/// </para>
/// </summary>
public static class MicroserviceRules
{
    // Third-party assemblies that must not leak past their proper layer.
    private const string PersistenceAssemblies =
        @"^(?:Microsoft\.EntityFrameworkCore|Microsoft\.Azure\.Cosmos|System\.Data\.SqlClient|Microsoft\.Data\.SqlClient|Dapper|MongoDB\.Driver|StackExchange\.Redis).*";

    private const string MessagingAssemblies =
        @"^(?:Azure\.Messaging\.ServiceBus|RabbitMQ\.Client|Confluent\.Kafka|MassTransit).*";

    private const string WebHostAssemblies =
        @"^(?:Microsoft\.AspNetCore|Microsoft\.Extensions\.Hosting).*";

    // =======================================================================
    // 1. SERVICE AUTONOMY
    //    "each must be developed autonomously and be deployable independently"
    // =======================================================================

    /// <summary>
    /// A1. One service must never reach into another service's private layers.
    /// This is the rule that makes the difference between a microservice
    /// solution and a distributed monolith sharing a repository.
    /// </summary>
    public static IArchRule ServiceMustNotTouchAnotherServicesInternals(
        ServiceSlice from,
        ServiceSlice to) =>
        Types()
            .That().ResideInNamespaceMatching(from.Anything)
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(to.Internals)
            .Because(
                $"{from.Name} must be deployable without rebuilding {to.Name}; " +
                $"the only legitimate seam is {to.Name}.Contracts");

    /// <summary>
    /// A2. A service's Contracts assembly is its published API. It must stay
    /// free of that service's own internals, otherwise consuming it drags the
    /// whole service along and the seam is worthless.
    /// </summary>
    public static IArchRule ContractsMustNotLeakInternals(ServiceSlice service) =>
        Types()
            .That().ResideInNamespaceMatching(service.Contracts)
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(service.Internals)
            .Because(
                "a contract that references domain or infrastructure types forces " +
                "every consumer to take a dependency on this service's internals");

    /// <summary>
    /// A3. No shared kitchen-sink library. A "Common" or "Shared" assembly
    /// referenced by multiple services recreates the coupling microservices
    /// exist to remove, and becomes a deployment chokepoint.
    /// </summary>
    public static IArchRule NoSharedKitchenSinkLibrary(string company) =>
        Types()
            .That().ResideInNamespaceMatching($@"^{company}\..*")
            .Should().NotDependOnAnyTypesThat()
            .ResideInNamespaceMatching($@"^{company}\.(?:Shared|Common|Core|Utilities|Framework)(?:\..*)?$")
            .Because(
                "a library shared across services couples their release cycles; " +
                "duplicate the handful of types instead");

    // =======================================================================
    // 2. LAYERING WITHIN A SERVICE
    // =======================================================================

    /// <summary>
    /// L1. The domain model depends on nothing else in the service.
    /// "each microservice should own its related domain data model and domain logic".
    /// </summary>
    public static IArchRule DomainMustNotDependOnOuterLayers(ServiceSlice service) =>
        Types()
            .That().ResideInNamespaceMatching(service.Layer("Domain"))
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(
                $@"^{System.Text.RegularExpressions.Regex.Escape(service.Root)}\.(?:Application|Infrastructure|Api)(?:\..*)?$")
            .Because("the domain model sits at the centre; dependencies point inward");

    /// <summary>
    /// L2. The domain is persistence-ignorant and host-ignorant. It must be
    /// testable with no database, no broker, and no web host.
    /// </summary>
    public static IArchRule DomainMustBeInfrastructureIgnorant(ServiceSlice service) =>
        Types()
            .That().ResideInNamespaceMatching(service.Layer("Domain"))
            .Should().NotDependOnAnyTypesThat().ResideInAssemblyMatching(PersistenceAssemblies)
            .AndShould().NotDependOnAnyTypesThat().ResideInAssemblyMatching(MessagingAssemblies)
            .AndShould().NotDependOnAnyTypesThat().ResideInAssemblyMatching(WebHostAssemblies)
            .Because("domain logic must run in a unit test with no external dependencies");

    /// <summary>
    /// L3. Application orchestrates through abstractions; it does not know how
    /// they are implemented. This is what keeps storage technology swappable
    /// per service.
    /// </summary>
    public static IArchRule ApplicationMustNotDependOnInfrastructure(ServiceSlice service) =>
        Types()
            .That().ResideInNamespaceMatching(service.Layer("Application"))
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(service.Layer("Infrastructure"))
            .Because("use cases depend on interfaces owned by the service, not on EF Core wiring");

    /// <summary>
    /// L4. Application holds no transport concerns. A use case must be callable
    /// from HTTP, a queue handler, or a test with equal ease.
    /// </summary>
    public static IArchRule ApplicationMustNotDependOnWebHost(ServiceSlice service) =>
        Types()
            .That().ResideInNamespaceMatching(service.Layer("Application"))
            .Should().NotDependOnAnyTypesThat().ResideInAssemblyMatching(WebHostAssemblies)
            .Because("transport is an adapter concern that belongs in the Api layer");

    /// <summary>
    /// L5. Api is the composition root. Nothing may depend on it, or the
    /// dependency graph has been inverted.
    /// </summary>
    public static IArchRule NothingMayDependOnTheApiLayer(ServiceSlice service) =>
        Types()
            .That().ResideInNamespaceMatching(
                $@"^{System.Text.RegularExpressions.Regex.Escape(service.Root)}\.(?:Domain|Application|Infrastructure|Contracts)(?:\..*)?$")
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(service.Layer("Api"))
            .Because("the host composes the service; the service must not reach back into the host");

    // =======================================================================
    // 3. DATA SOVEREIGNTY
    //    "sovereignty and decentralized data management"
    // =======================================================================

    /// <summary>
    /// D1. Database context types live only in Infrastructure. A DbContext in
    /// Application or Api means the persistence model has escaped its service.
    /// </summary>
    public static IArchRule DbContextMustLiveInInfrastructure(ServiceSlice service) =>
        Classes()
            .That().HaveNameEndingWith("DbContext")
            .And().ResideInNamespaceMatching(service.Anything)
            .Should().ResideInNamespaceMatching(service.Layer("Infrastructure"))
            .Because("the storage model is private to the service that owns the data");

    /// <summary>
    /// D2. Only Infrastructure talks to a database. Anything else is a direct
    /// query from a layer that should not know the storage technology.
    /// </summary>
    public static IArchRule OnlyInfrastructureMayUsePersistence(ServiceSlice service) =>
        Types()
            .That().ResideInNamespaceMatching(
                $@"^{System.Text.RegularExpressions.Regex.Escape(service.Root)}\.(?:Domain|Application|Api|Contracts)(?:\..*)?$")
            .Should().NotDependOnAnyTypesThat().ResideInAssemblyMatching(PersistenceAssemblies)
            .Because("centralising data access keeps query cost and schema change reviewable");

    /// <summary>
    /// D3. Repository implementations belong in Infrastructure; the interfaces
    /// they satisfy belong to the domain.
    /// </summary>
    public static IArchRule RepositoryImplementationsLiveInInfrastructure(ServiceSlice service) =>
        Classes()
            .That().HaveNameEndingWith("Repository")
            .And().ResideInNamespaceMatching(service.Anything)
            .Should().ResideInNamespaceMatching(service.Layer("Infrastructure"))
            .Because("the domain declares the interface, infrastructure provides the implementation");

    // =======================================================================
    // 4. EXPLICIT CONTRACTS
    //    "maintaining clear contracts between them"
    // =======================================================================

    /// <summary>
    /// C1. Integration events are the service's published vocabulary and must
    /// live in Contracts, not be scattered through the implementation.
    /// </summary>
    public static IArchRule IntegrationEventsLiveInContracts(ServiceSlice service) =>
        Classes()
            .That().HaveNameEndingWith("IntegrationEvent")
            .And().ResideInNamespaceMatching(service.Anything)
            .Should().ResideInNamespaceMatching(service.Contracts)
            .Because("anything another service can observe belongs in the published contract");

    /// <summary>
    /// C2. Published messages are immutable. A message that can be mutated
    /// after construction cannot be safely retried, fanned out, or cached.
    /// </summary>
    public static IArchRule IntegrationEventsAreImmutable(ServiceSlice service) =>
        Classes()
            .That().HaveNameEndingWith("IntegrationEvent")
            .And().ResideInNamespaceMatching(service.Anything)
            .Should().BeImmutable()
            .Because("messages crossing a service boundary must not change after they are created");

    // =======================================================================
    // 5. CROSS-CUTTING CONVENTIONS
    // =======================================================================

    /// <summary>
    /// N1. Asynchronous methods are named so callers can see it.
    /// <para>
    /// NOTE: an ArchUnitNET method member's <c>Name</c> is its full signature,
    /// e.g. <c>AddAsync(Acme.Ordering.Domain.Order,System.Threading.CancellationToken)</c>.
    /// <c>HaveNameEndingWith("Async")</c> therefore matches nothing and fails
    /// every method — a false positive that would discredit the whole suite.
    /// Match the identifier ahead of the parameter list instead.
    /// </para>
    /// <para>
    /// The application entry point is excluded. <c>Main</c> is named by the
    /// runtime, so <c>async Task Main</c> is correct and idiomatic; flagging it
    /// would be the rule fighting legitimate code rather than the code being
    /// wrong. This exclusion was added after the rule caught a real
    /// <c>Program.Main</c> and the rule, not the code, turned out to be at fault.
    /// </para>
    /// </summary>
    public static IArchRule AsyncMethodsAreNamedAsync(ServiceSlice service) =>
        MethodMembers()
            .That().ArePublic()
            .And().AreDeclaredIn(Types().That().ResideInNamespaceMatching(service.Anything))
            .And().HaveReturnType(typeof(Task))
            .And().DoNotHaveNameMatching(@"^Main\(.*$")
            .Should().HaveNameMatching(@"^[^(]*Async\(.*$")
            .Because("the Async suffix is the convention the whole .NET ecosystem reads");

    /// <summary>
    /// N2. Logging goes through ILogger. Console output is invisible to the
    /// monitoring and health checks a microservice deployment depends on.
    /// </summary>
    public static IArchRule NoConsoleLogging(ServiceSlice service) =>
        Types()
            .That().ResideInNamespaceMatching(service.Anything)
            .Should().NotDependOnAnyTypesThat().HaveFullNameMatching(@"^System\.Console$")
            .Because("structured logs are the only output an orchestrator can observe");

    /// <summary>
    /// N3. HttpClient is resolved from the factory. Direct construction leaks
    /// sockets and bypasses resilience policies — a classic microservice fault.
    /// </summary>
    public static IArchRule NoDirectHttpClientConstruction(ServiceSlice service) =>
        Types()
            .That().ResideInNamespaceMatching(service.Anything)
            .Should().NotDependOnAnyTypesThat().HaveFullNameMatching(@"^System\.Net\.Http\.HttpClient$")
            .Because("HttpClient must come from IHttpClientFactory to pool sockets and apply policies");

    // =======================================================================
    // 6. SECURITY AND DEPENDENCY POLICY
    // =======================================================================

    /// <summary>S1. Broken hashing algorithms are not used anywhere.</summary>
    public static IArchRule NoBrokenCryptography(ServiceSlice service) =>
        Types()
            .That().ResideInNamespaceMatching(service.Anything)
            .Should().NotDependOnAnyTypesThat()
            .HaveFullNameMatching(@"^System\.Security\.Cryptography\.(?:MD5|SHA1|DES|TripleDES|RC2)$")
            .Because("these algorithms are broken and fail security review");

    /// <summary>S2. Deprecated and non-standard dependencies stay out.</summary>
    public static IArchRule NoForbiddenDependencies(ServiceSlice service) =>
        Types()
            .That().ResideInNamespaceMatching(service.Anything)
            .Should().NotDependOnAnyTypesThat()
            .ResideInAssemblyMatching(@"^(?:System\.Data\.SqlClient|Newtonsoft\.Json)$")
            .Because("System.Data.SqlClient is deprecated and JSON is standardised on System.Text.Json");

    // =======================================================================
    // 7. INTERNAL STRUCTURE
    // =======================================================================

    /// <summary>
    /// X1. No dependency cycles between a service's own layers. One rule,
    /// permanent protection of the whole module graph.
    /// </summary>
    public static SliceRule NoCyclesWithinService(ServiceSlice service) =>
        SliceRuleDefinition
            .Slices()
            .Matching($"{service.Root}.(*)")
            .Should().BeFreeOfCycles();
}
