using Turpinverse.Core.Models;
using Turpinverse.Core.Validation;

namespace Turpinverse.Core.UnitTests.Validation;

[Trait("Category", "CanonValidation")]
public class ProjectTaskValidatorTests
{
    private readonly CanonValidator _validator = new();

    [Fact]
    public void Validate_DuplicateTaskId_FailsVr103()
    {
        var canon = CreateCanon(
        [
            Task("task-001"),
            Task("task-001")
        ]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-103" && v.EntityId == "task-001");
    }

    [Fact]
    public void Validate_UnknownProjectId_FailsVr103()
    {
        var canon = CreateCanon([Task("task-001", projectId: "missing-project")]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-103" && v.EntityId == "task-001");
    }

    [Fact]
    public void Validate_FewerThanFourTasks_FailsVr103()
    {
        var canon = CreateCanon([Task("task-001")]);

        var result = _validator.Validate(canon);

        Assert.Contains(result.Violations, v => v.Rule == "VR-103" && v.EntityId == "projectTasks");
    }

    private static Canon CreateCanon(IReadOnlyList<ProjectTask> tasks) =>
        new()
        {
            Version = "1.9.0",
            Personas = [],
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
            ProjectTasks = tasks
        };

    private static ProjectTask Task(string taskId, string projectId = "palmer-identity-vault") =>
        new()
        {
            TaskId = taskId,
            ProjectId = projectId,
            Name = "Example task",
            IsBillable = true,
            Status = "Active"
        };
}
