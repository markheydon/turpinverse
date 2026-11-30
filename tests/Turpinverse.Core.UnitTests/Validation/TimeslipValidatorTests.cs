using Turpinverse.Core.Models;
using Turpinverse.Core.Validation;

namespace Turpinverse.Core.UnitTests.Validation;

[Trait("Category", "CanonValidation")]
public class TimeslipValidatorTests
{
    private readonly CanonValidator _validator = new();

    [Fact]
    public void Validate_BillableTimeslipOnNonBillableTask_FailsVr104()
    {
        var canon = CreateCanon(
            [Timeslip("ts-001", billable: true)],
            [NonBillableTask("task-001")]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-104" && v.EntityId == "ts-001");
    }

    [Fact]
    public void Validate_UnknownInvoice_UsesTimeslipEntityId()
    {
        var canon = CreateCanon(
            [Timeslip("ts-001", invoiceId: "invoice-missing")],
            [BillableTask("task-001")],
            projects: [PalmerProject()]);

        var result = _validator.Validate(canon);

        Assert.Contains(
            result.Violations,
            v => v.Rule == "VR-104"
                && v.EntityId == "ts-001"
                && v.Message.Contains("invoice-missing", StringComparison.Ordinal));
        Assert.DoesNotContain(
            result.Violations,
            v => v.Rule == "VR-104" && v.EntityId == "invoice-missing");
    }

    [Fact]
    public void Validate_HoursAboveMaximum_FailsVr104()
    {
        var canon = CreateCanon(
            [Timeslip("ts-001", hours: 25m)],
            [BillableTask("task-001")]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-104" && v.EntityId == "ts-001");
    }

    [Fact]
    public void Validate_TaskProjectMismatch_FailsVr104()
    {
        var canon = CreateCanon(
            [Timeslip("ts-001", projectId: "black-bess-route-optimiser")],
            [BillableTask("task-001", projectId: "palmer-identity-vault")]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-104" && v.EntityId == "ts-001");
    }

    private static Canon CreateCanon(
        IReadOnlyList<Timeslip> timeslips,
        IReadOnlyList<ProjectTask> tasks,
        IReadOnlyList<Project>? projects = null) =>
        new()
        {
            Version = "1.9.0",
            Personas = [Persona("mary-brazier")],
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
            TaxRates = [],
            Products = [],
            Projects = projects ?? [],
            ProjectTasks = tasks,
            Timeslips = timeslips
        };

    private static Project PalmerProject() =>
        new()
        {
            Id = "palmer-identity-vault",
            Title = "Palmer Identity Vault",
            Summary = "Summary",
            Image = "/img.png",
            Tags = ["security"],
            Links = [],
            OrganisationId = "turpin-enterprises"
        };

    private static Timeslip Timeslip(
        string timeslipId,
        string taskId = "task-001",
        string projectId = "palmer-identity-vault",
        bool billable = false,
        decimal hours = 1m,
        string? invoiceId = null) =>
        new()
        {
            TimeslipId = timeslipId,
            TaskId = taskId,
            ProjectId = projectId,
            PersonaId = "mary-brazier",
            WorkDate = "2026-01-15",
            Hours = hours,
            Billable = billable,
            InvoiceId = invoiceId
        };

    private static ProjectTask BillableTask(string taskId, string projectId = "palmer-identity-vault") =>
        new()
        {
            TaskId = taskId,
            ProjectId = projectId,
            Name = "Billable task",
            IsBillable = true,
            Status = "Active"
        };

    private static ProjectTask NonBillableTask(string taskId) => BillableTask(taskId) with { IsBillable = false };

    private static Persona Persona(string id) =>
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
            OrganisationIds = ["turpin-enterprises"],
            Email = "example@turpinverse.uk"
        };
}
