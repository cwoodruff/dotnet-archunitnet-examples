using Violations.Billing.Domain;

namespace Violations.Billing.Contracts;

public sealed class InvoiceRaisedIntegrationEvent
{
    // VIOLATION (C2): mutable message crossing a service boundary.
    public Guid InvoiceId { get; set; }

    // VIOLATION (A2): the published contract drags in a domain type.
    public Invoice? Source { get; set; }
}
