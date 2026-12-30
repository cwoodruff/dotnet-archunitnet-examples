namespace Acme.ArchitectureTests.Architecture;

/// <summary>
/// Describes one microservice as a set of namespace patterns.
/// <para>
/// Everything in this suite is expressed in terms of namespaces rather than
/// concrete types, so the rules survive refactoring and can be pointed at any
/// solution that follows the <c>&lt;Company&gt;.&lt;Service&gt;.&lt;Layer&gt;</c>
/// convention. Type-name-based rules are deliberately avoided: they are the
/// main source of brittle architecture tests.
/// </para>
/// </summary>
/// <param name="Company">Root namespace segment, e.g. <c>Acme</c>.</param>
/// <param name="Name">Service name, e.g. <c>Ordering</c>.</param>
public sealed record ServiceSlice(string Company, string Name)
{
    /// <summary>Layers that are private to the service.</summary>
    public static readonly string[] InternalLayers =
        ["Domain", "Application", "Infrastructure", "Api"];

    public string Root => $"{Company}.{Name}";

    /// <summary>Regex matching one layer's namespace and everything beneath it.</summary>
    public string Layer(string layer) => Escaped($"{Root}.{layer}");

    /// <summary>Regex matching every namespace owned by this service.</summary>
    public string Anything => Escaped(Root);

    /// <summary>
    /// Regex matching the service's private layers — everything except
    /// <c>Contracts</c>. This is the surface other services must never touch.
    /// </summary>
    public string Internals =>
        $@"^{Regex(Root)}\.(?:{string.Join("|", InternalLayers)})(?:\..*)?$";

    /// <summary>
    /// Regex matching the service's published contract. This is the only
    /// assembly another service is allowed to reference.
    /// </summary>
    public string Contracts => Layer("Contracts");

    public override string ToString() => Root;

    private static string Escaped(string ns) => $@"^{Regex(ns)}(?:\..*)?$";

    private static string Regex(string literal) =>
        System.Text.RegularExpressions.Regex.Escape(literal);
}
