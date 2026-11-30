using Turpinverse.Core.Models;
using Turpinverse.Core.Validation;

namespace Turpinverse.Core.UnitTests.Validation;

[Trait("Category", "CanonValidation")]
public class AccountingFixtureValidatorTests
{
    private readonly CanonValidator _validator = new();

    [Fact]
    public void Validate_CapitalAssetDisposedBeforePurchased_FailsVr115()
    {
        var canon = MinimalCanon(
            capitalAssets:
            [
                new CapitalAsset
                {
                    CapitalAssetId = "asset-1",
                    Description = "Vehicle",
                    PurchasedOn = "2026-06-01",
                    DisposedOn = "2026-01-01"
                },
                new CapitalAsset
                {
                    CapitalAssetId = "asset-2",
                    Description = "Equipment",
                    PurchasedOn = "2025-01-01"
                }
            ],
            expenses:
            [
                new Expense
                {
                    ExpenseId = "expense-001",
                    PersonaId = "mary-brazier",
                    ExpenseDate = "2026-01-15",
                    Description = "Capital purchase",
                    AmountExTax = 1000m,
                    TaxRateId = "tax-standard",
                    TaxAmount = 200m,
                    Total = 1200m,
                    Currency = "GBP",
                    Billable = false,
                    Status = "Submitted",
                    IsCapitalPurchase = true
                }
            ]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-115" && v.EntityId == "asset-1");
    }

    [Fact]
    public void Validate_BillLineRebillTypeWithoutFactor_FailsVr108()
    {
        var canon = MinimalCanon(
            bills:
            [
                BillWithLine(rebillType: "markup", rebillFactor: null)
            ]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-108");
    }

    private static Canon MinimalCanon(
        IReadOnlyList<CapitalAsset>? capitalAssets = null,
        IReadOnlyList<Expense>? expenses = null,
        IReadOnlyList<Bill>? bills = null) =>
        new()
        {
            Version = "1.10.0",
            Personas = [Persona()],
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
            Products =
            [
                new()
                {
                    ProductId = "highway-risk-day-rate",
                    Name = "Day rate",
                    Description = "Desc",
                    UnitPrice = 1200,
                    TaxRateId = "tax-standard",
                    UnitOfMeasure = "day",
                    Status = "active"
                }
            ],
            CapitalAssets = capitalAssets ?? [],
            Expenses = expenses ?? [],
            Bills = bills ?? []
        };

    private static Bill BillWithLine(string? rebillType, decimal? rebillFactor) =>
        new()
        {
            BillId = "bill-1",
            BillNumber = "BILL-2026-0001",
            SupplierAccountId = "king-equine-trading",
            Status = "Authorised",
            IssueDate = "2026-01-01",
            DueDate = "2026-02-01",
            Currency = "GBP",
            Subtotal = 2000,
            TaxTotal = 400,
            Total = 2400,
            AmountDue = 2400,
            Lines =
            [
                new BillLine
                {
                    Description = "Service",
                    Quantity = 1,
                    UnitPrice = 1000,
                    TaxRateId = "tax-standard",
                    LineTotal = 1000,
                    ProductId = "highway-risk-day-rate",
                    RebillType = rebillType,
                    RebillFactor = rebillFactor
                },
                new BillLine
                {
                    Description = "Service",
                    Quantity = 1,
                    UnitPrice = 1000,
                    TaxRateId = "tax-standard",
                    LineTotal = 1000,
                    ProductId = "highway-risk-day-rate"
                }
            ]
        };

    private static Persona Persona() =>
        new()
        {
            Id = "mary-brazier",
            DisplayName = "Mary Brazier",
            HistoricalName = "Mary Brazier",
            Title = "Title",
            Status = "active",
            Biography = "Bio",
            HistoricalAnchor = "Legend",
            IsFictionalExtension = false,
            OrganisationIds = ["turpin-enterprises"],
            Email = "mary@turpinverse.uk"
        };
}
