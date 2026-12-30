namespace Violations.Billing.Domain;

public sealed class Invoice
{
    public Guid Id { get; set; }

    public decimal Amount { get; set; }
}
