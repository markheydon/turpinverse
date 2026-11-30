using Turpinverse.Core.Abstractions;
using Turpinverse.Core.Models;
using Turpinverse.Data.Repositories;

namespace Turpinverse.Core.UnitTests.Validation;

[Trait("Category", "CanonValidation")]
public class CanonOneContactSeederJoinTests
{
    private readonly ICanonRepository _repository = new JsonCanonRepository();

    private static readonly HashSet<string> ExpectedLinkedContactSplits =
    [
        "creditNoteReconciliation:cnr-001",
        "creditNote:crn-002:invoice:inv-006",
        "invoice:inv-005:case:case-014",
        "invoice:inv-006:deal:deal-018",
        "bill:bill-003:deal:deal-017",
        "bill:bill-003:case:case-011",
        "invoiceLine:inv-008:quote:quote-004",
    ];

    [Fact]
    public async Task LoadedCanon_LinkedRowsWithContactSplits_MatchesDocumentedInventory()
    {
        var canon = await _repository.LoadAsync(TestContext.Current.CancellationToken);
        var splits = CollectLinkedContactSplits(canon);

        Assert.Equal(ExpectedLinkedContactSplits, splits);
    }

    [Fact]
    public async Task LoadedCanon_Note001_IsOnlyMultiOrganisationPersonaContactNote()
    {
        var canon = await _repository.LoadAsync(TestContext.Current.CancellationToken);
        var personaOrgCounts = canon.Personas.ToDictionary(
            p => p.Id,
            p => p.OrganisationIds.Count,
            StringComparer.Ordinal);

        var ambiguousContactNotes = canon.Notes
            .Where(n => !string.IsNullOrWhiteSpace(n.ContactId)
                && personaOrgCounts.TryGetValue(n.ContactId, out var count)
                && count > 1)
            .Select(n => n.NoteId)
            .ToList();

        Assert.Equal(["note-001"], ambiguousContactNotes);

        var note = canon.Notes.First(n => n.NoteId == "note-001");
        Assert.Equal("dick-turpin", note.ContactId);

        var dick = canon.Personas.First(p => p.Id == "dick-turpin");
        Assert.Equal(["essex-gang", "turpin-enterprises"], dick.OrganisationIds);
    }

    private static HashSet<string> CollectLinkedContactSplits(Canon canon)
    {
        var splits = new HashSet<string>(StringComparer.Ordinal);

        var invoicesById = canon.Invoices.ToDictionary(i => i.InvoiceId, StringComparer.Ordinal);
        var creditNotesById = canon.CreditNotes.ToDictionary(c => c.CreditNoteId, StringComparer.Ordinal);
        var quotesById = canon.Quotes.ToDictionary(q => q.QuoteId, StringComparer.Ordinal);
        var salesOrdersById = canon.SalesOrders.ToDictionary(s => s.SalesOrderId, StringComparer.Ordinal);
        var dealsById = canon.Deals.ToDictionary(d => d.DealId, StringComparer.Ordinal);
        var casesById = canon.Cases.ToDictionary(c => c.CaseId, StringComparer.Ordinal);

        foreach (var creditNote in canon.CreditNotes)
        {
            if (string.IsNullOrWhiteSpace(creditNote.InvoiceId)
                || string.IsNullOrWhiteSpace(creditNote.ContactId)
                || !invoicesById.TryGetValue(creditNote.InvoiceId, out var invoice)
                || string.IsNullOrWhiteSpace(invoice.ContactId)
                || !string.Equals(creditNote.AccountId, invoice.AccountId, StringComparison.Ordinal))
            {
                continue;
            }

            if (!string.Equals(creditNote.ContactId, invoice.ContactId, StringComparison.Ordinal))
            {
                splits.Add($"creditNote:{creditNote.CreditNoteId}:invoice:{invoice.InvoiceId}");
            }
        }

        foreach (var reconciliation in canon.CreditNoteReconciliations)
        {
            if (!creditNotesById.TryGetValue(reconciliation.CreditNoteId, out var creditNote)
                || !invoicesById.TryGetValue(reconciliation.InvoiceId, out var invoice)
                || string.IsNullOrWhiteSpace(creditNote.ContactId)
                || string.IsNullOrWhiteSpace(invoice.ContactId))
            {
                continue;
            }

            if (!string.Equals(creditNote.ContactId, invoice.ContactId, StringComparison.Ordinal))
            {
                splits.Add($"creditNoteReconciliation:{reconciliation.ReconciliationId}");
            }
        }

        foreach (var quote in canon.Quotes)
        {
            AddDealSplit(splits, "quote", quote.QuoteId, quote.AccountId, quote.ContactId, quote.DealId, dealsById);
        }

        foreach (var order in canon.SalesOrders)
        {
            AddDealSplit(splits, "salesOrder", order.SalesOrderId, order.AccountId, order.ContactId, order.DealId, dealsById);

            foreach (var line in order.Lines)
            {
                if (string.IsNullOrWhiteSpace(line.QuoteId)
                    || string.IsNullOrWhiteSpace(order.ContactId)
                    || !quotesById.TryGetValue(line.QuoteId, out var quote)
                    || string.IsNullOrWhiteSpace(quote.ContactId)
                    || !string.Equals(order.AccountId, quote.AccountId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!string.Equals(order.ContactId, quote.ContactId, StringComparison.Ordinal))
                {
                    splits.Add($"salesOrderLine:{order.SalesOrderId}:quote:{quote.QuoteId}");
                }
            }
        }

        foreach (var invoice in canon.Invoices)
        {
            AddDealSplit(splits, "invoice", invoice.InvoiceId, invoice.AccountId, invoice.ContactId, invoice.DealId, dealsById);
            AddCaseSplit(splits, "invoice", invoice.InvoiceId, invoice.AccountId, invoice.ContactId, invoice.CaseId, casesById);

            foreach (var line in invoice.Lines)
            {
                if (!string.IsNullOrWhiteSpace(line.QuoteId)
                    && !string.IsNullOrWhiteSpace(invoice.ContactId)
                    && quotesById.TryGetValue(line.QuoteId, out var quote)
                    && !string.IsNullOrWhiteSpace(quote.ContactId)
                    && string.Equals(invoice.AccountId, quote.AccountId, StringComparison.Ordinal)
                    && !string.Equals(invoice.ContactId, quote.ContactId, StringComparison.Ordinal))
                {
                    splits.Add($"invoiceLine:{invoice.InvoiceId}:quote:{quote.QuoteId}");
                }

                if (!string.IsNullOrWhiteSpace(line.SalesOrderId)
                    && !string.IsNullOrWhiteSpace(invoice.ContactId)
                    && salesOrdersById.TryGetValue(line.SalesOrderId, out var order)
                    && !string.IsNullOrWhiteSpace(order.ContactId)
                    && string.Equals(invoice.AccountId, order.AccountId, StringComparison.Ordinal)
                    && !string.Equals(invoice.ContactId, order.ContactId, StringComparison.Ordinal))
                {
                    splits.Add($"invoiceLine:{invoice.InvoiceId}:salesOrder:{order.SalesOrderId}");
                }
            }
        }

        foreach (var bill in canon.Bills)
        {
            AddDealSplit(
                splits,
                "bill",
                bill.BillId,
                bill.SupplierAccountId,
                bill.ContactId,
                bill.DealId,
                dealsById);
            AddCaseSplit(
                splits,
                "bill",
                bill.BillId,
                bill.SupplierAccountId,
                bill.ContactId,
                bill.CaseId,
                casesById);
        }

        return splits;
    }

    private static void AddDealSplit(
        HashSet<string> splits,
        string entityType,
        string entityId,
        string accountId,
        string? entityContactId,
        string? dealId,
        IReadOnlyDictionary<string, Deal> dealsById)
    {
        if (string.IsNullOrWhiteSpace(dealId)
            || string.IsNullOrWhiteSpace(entityContactId)
            || !dealsById.TryGetValue(dealId, out var deal)
            || string.IsNullOrWhiteSpace(deal.ContactId)
            || !string.Equals(accountId, deal.AccountId, StringComparison.Ordinal))
        {
            return;
        }

        if (!string.Equals(entityContactId, deal.ContactId, StringComparison.Ordinal))
        {
            splits.Add($"{entityType}:{entityId}:deal:{deal.DealId}");
        }
    }

    private static void AddCaseSplit(
        HashSet<string> splits,
        string entityType,
        string entityId,
        string accountId,
        string? entityContactId,
        string? caseId,
        IReadOnlyDictionary<string, Case> casesById)
    {
        if (string.IsNullOrWhiteSpace(caseId)
            || string.IsNullOrWhiteSpace(entityContactId)
            || !casesById.TryGetValue(caseId, out var caseRecord)
            || string.IsNullOrWhiteSpace(caseRecord.ContactId)
            || !string.Equals(accountId, caseRecord.AccountId, StringComparison.Ordinal))
        {
            return;
        }

        if (!string.Equals(entityContactId, caseRecord.ContactId, StringComparison.Ordinal))
        {
            splits.Add($"{entityType}:{entityId}:case:{caseRecord.CaseId}");
        }
    }
}
