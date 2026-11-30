using Turpinverse.Core.Models;
using Turpinverse.Core.Validation;

namespace Turpinverse.Core.UnitTests.Validation;

[Trait("Category", "CanonValidation")]
public class ExpenseValidatorTests
{
    private readonly CanonValidator _validator = new();

    [Fact]
    public void Validate_DuplicateExpenseId_FailsVr100()
    {
        var canon = CreateCanon(
        [
            Expense("expense-001"),
            Expense("expense-001")
        ]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-100" && v.EntityId == "expense-001");
    }

    [Fact]
    public void Validate_FewerThanSixExpenses_FailsVr100()
    {
        var canon = CreateCanon([Expense("expense-001")]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-100" && v.EntityId == "expenses");
    }

    [Fact]
    public void Validate_NonTurpinSubmitter_FailsVr101()
    {
        var canon = CreateCanon(
            [Expense("expense-001", personaId: "external-persona")],
            personas:
            [
                Persona("external-persona", organisationIds: ["highway-commission"])
            ]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-101" && v.EntityId == "expense-001");
    }

    [Fact]
    public void Validate_MarkupWithoutBillableToProjectId_FailsVr101()
    {
        var canon = CreateCanon([Expense("expense-001", markupPercent: 10m)]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-101" && v.EntityId == "expense-001");
    }

    [Fact]
    public void Validate_TaxAmountMismatch_FailsVr101()
    {
        var canon = CreateCanon([Expense("expense-001", taxAmount: 99m, total: 199m)]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-101" && v.EntityId == "expense-001");
    }

    [Fact]
    public void Validate_HasReceiptWithoutReceiptFile_FailsVr106()
    {
        var canon = CreateCanon([Expense("expense-001", hasReceipt: true)]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-106" && v.EntityId == "expense-001");
    }

    [Fact]
    public void Validate_ReceiptFileWhenNotReceipted_FailsVr106()
    {
        var canon = CreateCanon([Expense("expense-001", receiptFile: "fixtures/receipt.png")]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-106" && v.EntityId == "expense-001");
    }

    [Fact]
    public void Validate_ReceiptFileOutsideFixtures_FailsVr106()
    {
        var canon = CreateCanon([Expense("expense-001", hasReceipt: true, receiptFile: "receipt.png")]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-106" && v.EntityId == "expense-001");
    }

    private static Canon CreateCanon(
        IReadOnlyList<Expense> expenses,
        IReadOnlyList<Persona>? personas = null) =>
        new()
        {
            Version = "1.9.0",
            Personas = personas ?? [Persona("mary-brazier")],
            Organisations = [],
            Events = [],
            Aliases = [],
            ToneGuidelines = new ToneGuidelines
            {
                Version = "1.0.0",
                Principles = ["A", "B", "C"],
                Examples = [],
                ForbiddenPatterns = []
            },
            TaxRates =
            [
                new() { TaxRateId = "tax-standard", Name = "Standard", Code = "S", Percentage = 20m, Description = "Standard VAT" }
            ],
            Products = [],
            Expenses = expenses
        };

    private static Expense Expense(
        string expenseId,
        string personaId = "mary-brazier",
        decimal amountExTax = 100m,
        decimal taxAmount = 20m,
        decimal total = 120m,
        decimal? markupPercent = null,
        string? billableToProjectId = null,
        bool? hasReceipt = null,
        string? receiptFile = null) =>
        new()
        {
            ExpenseId = expenseId,
            PersonaId = personaId,
            ExpenseDate = "2026-01-15",
            Description = "Example expense",
            AmountExTax = amountExTax,
            TaxRateId = "tax-standard",
            TaxAmount = taxAmount,
            Total = total,
            Currency = "GBP",
            Billable = billableToProjectId is not null,
            BillableToProjectId = billableToProjectId,
            MarkupPercent = markupPercent,
            HasReceipt = hasReceipt,
            ReceiptFile = receiptFile,
            Status = "Submitted"
        };

    private static Persona Persona(string id, IReadOnlyList<string>? organisationIds = null) =>
        new()
        {
            Id = id,
            DisplayName = "Example Person",
            HistoricalName = "Example Person",
            Title = "Title",
            Status = "active",
            Biography = "Bio",
            HistoricalAnchor = "Legend",
            IsFictionalExtension = false,
            OrganisationIds = organisationIds ?? ["turpin-enterprises"],
            Email = "example@turpinverse.uk"
        };
}
