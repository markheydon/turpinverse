namespace Turpinverse.Core.Models;

public sealed record Canon
{
    public required string Version { get; init; }
    public required IReadOnlyList<Persona> Personas { get; init; }
    public required IReadOnlyList<Organisation> Organisations { get; init; }
    public required IReadOnlyList<CanonEvent> Events { get; init; }
    public required IReadOnlyList<AliasMap> Aliases { get; init; }
    public required ToneGuidelines ToneGuidelines { get; init; }
    public IReadOnlyList<Deal> Deals { get; init; } = [];
    public IReadOnlyList<Case> Cases { get; init; } = [];
    public IReadOnlyList<Experience> Experience { get; init; } = [];
    public IReadOnlyList<Education> Education { get; init; } = [];
    public IReadOnlyList<Project> Projects { get; init; } = [];
    public IReadOnlyList<Achievement> Achievements { get; init; } = [];
    public IReadOnlyList<Article> Articles { get; init; } = [];
    public IReadOnlyList<Gallery> Galleries { get; init; } = [];
    public IReadOnlyList<ProfessionalExtras> ProfessionalExtras { get; init; } = [];
    public IReadOnlyList<Product> Products { get; init; } = [];
    public IReadOnlyList<TaxRate> TaxRates { get; init; } = [];
    public IReadOnlyList<Lead> Leads { get; init; } = [];
    public IReadOnlyList<Quote> Quotes { get; init; } = [];
    public IReadOnlyList<Invoice> Invoices { get; init; } = [];
    public IReadOnlyList<Payment> Payments { get; init; } = [];
    public IReadOnlyList<CreditNote> CreditNotes { get; init; } = [];
    public IReadOnlyList<SalesOrder> SalesOrders { get; init; } = [];
    public IReadOnlyList<Bill> Bills { get; init; } = [];
    public IReadOnlyList<Activity> Activities { get; init; } = [];
    public IReadOnlyList<Expense> Expenses { get; init; } = [];
    public IReadOnlyList<ProjectTask> ProjectTasks { get; init; } = [];
    public IReadOnlyList<Timeslip> Timeslips { get; init; } = [];
    public IReadOnlyList<CanonNote> Notes { get; init; } = [];
    public IReadOnlyList<BankAccount> BankAccounts { get; init; } = [];
    public IReadOnlyList<BankTransactionExplanation> BankTransactionExplanations { get; init; } = [];
    public IReadOnlyList<CreditNoteReconciliation> CreditNoteReconciliations { get; init; } = [];
    public IReadOnlyList<PriceListItem> PriceListItems { get; init; } = [];
    public IReadOnlyList<StockItem> StockItems { get; init; } = [];
    public IReadOnlyList<RecurringInvoice> RecurringInvoices { get; init; } = [];
    public IReadOnlyList<CapitalAsset> CapitalAssets { get; init; } = [];
}
