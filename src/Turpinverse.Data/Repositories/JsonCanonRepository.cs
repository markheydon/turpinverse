using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Turpinverse.Core.Abstractions;
using Turpinverse.Core.Models;

namespace Turpinverse.Data.Repositories;

public sealed class JsonCanonRepository : ICanonRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly Assembly _assembly = typeof(JsonCanonRepository).Assembly;

    public async Task<Canon> LoadAsync(CancellationToken cancellationToken = default)
    {
        var version = await ReadStringPropertyAsync("canon.json", "version", cancellationToken);
        var personas = await ReadArrayAsync<Persona>("personas.json", cancellationToken);
        var organisations = await ReadArrayAsync<Organisation>("organisations.json", cancellationToken);
        var events = await ReadArrayAsync<CanonEvent>("events.json", cancellationToken);
        var aliases = await ReadArrayAsync<AliasMap>("aliases.json", cancellationToken);
        var toneGuidelines = await ReadObjectAsync<ToneGuidelines>("tone-guidelines.json", cancellationToken)
            ?? throw new InvalidOperationException("tone-guidelines.json is required.");
        var deals = await ReadArrayAsync<Deal>("deals.json", cancellationToken);
        var cases = await ReadArrayAsync<Case>("cases.json", cancellationToken);
        var experience = await ReadArrayAsync<Experience>("experience.json", cancellationToken);
        var education = await ReadArrayAsync<Education>("education.json", cancellationToken);
        var projects = await ReadArrayAsync<Project>("projects.json", cancellationToken);
        var achievements = await ReadArrayAsync<Achievement>("achievements.json", cancellationToken);
        var articles = await ReadArrayAsync<Article>("articles.json", cancellationToken);
        var galleries = await ReadArrayAsync<Gallery>("galleries.json", cancellationToken);
        var professionalExtras = await ReadArrayAsync<ProfessionalExtras>("professional-extras.json", cancellationToken);
        var products = await ReadArrayAsync<Product>("products.json", cancellationToken);
        var taxRates = await ReadArrayAsync<TaxRate>("tax-rates.json", cancellationToken);
        var leads = await ReadArrayAsync<Lead>("leads.json", cancellationToken);
        var quotes = await ReadArrayAsync<Quote>("quotes.json", cancellationToken);
        var invoices = await ReadArrayAsync<Invoice>("invoices.json", cancellationToken);
        var payments = await ReadArrayAsync<Payment>("payments.json", cancellationToken);
        var creditNotes = await ReadArrayAsync<CreditNote>("credit-notes.json", cancellationToken);
        var salesOrders = await ReadArrayAsync<SalesOrder>("sales-orders.json", cancellationToken);
        var bills = await ReadArrayAsync<Bill>("bills.json", cancellationToken);
        var activities = await ReadArrayAsync<Activity>("activities.json", cancellationToken);
        var expenses = await ReadArrayAsync<Expense>("expenses.json", cancellationToken);
        var projectTasks = await ReadArrayAsync<ProjectTask>("project-tasks.json", cancellationToken);
        var timeslips = await ReadArrayAsync<Timeslip>("timeslips.json", cancellationToken);
        var notes = await ReadArrayAsync<CanonNote>("notes.json", cancellationToken);
        var bankAccounts = await ReadArrayAsync<BankAccount>("bank-accounts.json", cancellationToken);
        var bankExplanations = await ReadArrayAsync<BankTransactionExplanation>("bank-transaction-explanations.json", cancellationToken);
        var creditNoteReconciliations = await ReadArrayAsync<CreditNoteReconciliation>("credit-note-reconciliations.json", cancellationToken);
        var priceListItems = await ReadArrayAsync<PriceListItem>("price-list-items.json", cancellationToken);
        var stockItems = await ReadArrayAsync<StockItem>("stock-items.json", cancellationToken);
        var recurringInvoices = await ReadArrayAsync<RecurringInvoice>("recurring-invoices.json", cancellationToken);
        var capitalAssets = await ReadArrayAsync<CapitalAsset>("capital-assets.json", cancellationToken);

        return new Canon
        {
            Version = version ?? "1.0.0",
            Personas = personas,
            Organisations = organisations,
            Events = events,
            Aliases = aliases,
            ToneGuidelines = toneGuidelines,
            Deals = deals,
            Cases = cases,
            Experience = experience,
            Education = education,
            Projects = projects,
            Achievements = achievements,
            Articles = articles,
            Galleries = galleries,
            ProfessionalExtras = professionalExtras,
            Products = products,
            TaxRates = taxRates,
            Leads = leads,
            Quotes = quotes,
            Invoices = invoices,
            Payments = payments,
            CreditNotes = creditNotes,
            SalesOrders = salesOrders,
            Bills = bills,
            Activities = activities,
            Expenses = expenses,
            ProjectTasks = projectTasks,
            Timeslips = timeslips,
            Notes = notes,
            BankAccounts = bankAccounts,
            BankTransactionExplanations = bankExplanations,
            CreditNoteReconciliations = creditNoteReconciliations,
            PriceListItems = priceListItems,
            StockItems = stockItems,
            RecurringInvoices = recurringInvoices,
            CapitalAssets = capitalAssets
        };
    }

    private async Task<string?> ReadStringPropertyAsync(
        string fileName,
        string propertyName,
        CancellationToken cancellationToken)
    {
        await using var stream = OpenResource(fileName);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return document.RootElement.TryGetProperty(propertyName, out var property)
            ? property.GetString()
            : null;
    }

    private async Task<IReadOnlyList<T>> ReadArrayAsync<T>(string fileName, CancellationToken cancellationToken)
    {
        await using var stream = OpenResource(fileName);
        var items = await JsonSerializer.DeserializeAsync<List<T>>(stream, JsonOptions, cancellationToken);
        return items ?? [];
    }

    private async Task<T?> ReadObjectAsync<T>(string fileName, CancellationToken cancellationToken)
    {
        await using var stream = OpenResource(fileName);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken);
    }

    private Stream OpenResource(string fileName)
    {
        var resourceName = _assembly.GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith($".canon.{fileName}", StringComparison.OrdinalIgnoreCase));

        if (resourceName is null)
        {
            throw new FileNotFoundException($"Embedded canon resource not found: {fileName}");
        }

        return _assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException($"Unable to open embedded canon resource: {fileName}");
    }
}
