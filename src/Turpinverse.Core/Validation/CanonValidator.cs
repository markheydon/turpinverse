using System.Text.RegularExpressions;
using Turpinverse.Core.Models;
using Turpinverse.Core.Profile;

namespace Turpinverse.Core.Validation;

public sealed partial class CanonValidator
{
    private static readonly HashSet<string> ActiveDealStages = new(StringComparer.OrdinalIgnoreCase)
    {
        "Prospecting", "Qualification", "Proposal", "Negotiation"
    };

    public CanonValidationResult Validate(Canon canon)
    {
        var violations = new List<ValidationViolation>();
        violations.AddRange(CanonSchemaValidator.Validate(canon));

        var personaIds = canon.Personas.Select(p => p.Id).ToHashSet();
        var organisationIds = canon.Organisations.Select(o => o.Id).ToHashSet();
        var eventIds = canon.Events.Select(e => e.Id).ToHashSet();

        ValidatePersonaOrganisationReferences(canon, personaIds, organisationIds, violations);
        ValidateOrganisationMemberReferences(canon, personaIds, violations);
        ValidateBidirectionalMembership(canon, violations);
        ValidateAliases(canon, personaIds, violations);
        ValidateEvents(canon, personaIds, organisationIds, violations);
        ValidateDeals(canon, personaIds, organisationIds, violations);
        ValidateCases(canon, personaIds, organisationIds, eventIds, violations);
        ValidateJoinGraph(canon, personaIds, organisationIds, violations);
        ValidateDeceasedDealOwners(canon, violations);
        ValidateLegendEvents(canon, violations);
        ValidateMinimumVolumes(canon, violations);
        ValidateEventDateConsistency(canon, violations);
        ValidateCareerPortfolio(canon, personaIds, organisationIds, violations);
        ValidateArticlesAndGalleries(canon, personaIds, violations);
        ValidateProfessionalExtras(canon, personaIds, violations);
        ValidateAddresses(canon, violations);
        ValidateCatalogue(canon, violations);
        ValidateLeads(canon, personaIds, organisationIds, violations);
        ValidateQuotes(canon, personaIds, organisationIds, violations);
        ValidateSalesOrders(canon, personaIds, organisationIds, violations);
        ValidateInvoices(canon, personaIds, organisationIds, violations);
        ValidateBills(canon, personaIds, organisationIds, violations);
        ValidatePayments(canon, violations);
        ValidateCreditNotes(canon, personaIds, organisationIds, violations);
        ValidateActivities(canon, personaIds, violations);
        ValidateExpenses(canon, personaIds, violations);
        ValidateProjectTasks(canon, violations);
        ValidateTimeslips(canon, personaIds, violations);
        ValidateProjectBillingRates(canon, violations);
        ValidatePalmerWorkspace(canon, violations);
        ValidateNotes(canon, personaIds, violations);
        ValidateBankAccounts(canon, violations);
        ValidateBankTransactionExplanations(canon, violations);
        ValidateCreditNoteReconciliations(canon, violations);
        ValidatePriceListItems(canon, violations);
        ValidateCapitalAssetsAndPurchases(canon, violations);
        ValidateReferenceAccountingDatasets(canon, personaIds, organisationIds, violations);
        ValidateTone(canon, violations);

        var counts = new Dictionary<string, int>
        {
            ["personas"] = canon.Personas.Count,
            ["organisations"] = canon.Organisations.Count,
            ["events"] = canon.Events.Count,
            ["deals"] = canon.Deals.Count,
            ["cases"] = canon.Cases.Count,
            ["experience"] = canon.Experience.Count,
            ["education"] = canon.Education.Count,
            ["projects"] = canon.Projects.Count,
            ["achievements"] = canon.Achievements.Count,
            ["articles"] = canon.Articles.Count,
            ["galleries"] = canon.Galleries.Count,
            ["professionalExtras"] = canon.ProfessionalExtras.Count,
            ["products"] = canon.Products.Count,
            ["taxRates"] = canon.TaxRates.Count,
            ["leads"] = canon.Leads.Count,
            ["quotes"] = canon.Quotes.Count,
            ["invoices"] = canon.Invoices.Count,
            ["payments"] = canon.Payments.Count,
            ["creditNotes"] = canon.CreditNotes.Count,
            ["salesOrders"] = canon.SalesOrders.Count,
            ["bills"] = canon.Bills.Count,
            ["activities"] = canon.Activities.Count,
            ["expenses"] = canon.Expenses.Count,
            ["projectTasks"] = canon.ProjectTasks.Count,
            ["timeslips"] = canon.Timeslips.Count,
            ["notes"] = canon.Notes.Count,
            ["bankAccounts"] = canon.BankAccounts.Count,
            ["bankTransactionExplanations"] = canon.BankTransactionExplanations.Count,
            ["creditNoteReconciliations"] = canon.CreditNoteReconciliations.Count,
            ["priceListItems"] = canon.PriceListItems.Count,
            ["stockItems"] = canon.StockItems.Count,
            ["recurringInvoices"] = canon.RecurringInvoices.Count,
            ["capitalAssets"] = canon.CapitalAssets.Count
        };

        return new CanonValidationResult(
            violations.Count == 0,
            canon.Version,
            counts,
            violations);
    }

    private static void ValidatePersonaOrganisationReferences(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        foreach (var persona in canon.Personas)
        {
            foreach (var orgId in persona.OrganisationIds)
            {
                if (!organisationIds.Contains(orgId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-001",
                        $"Persona '{persona.Id}' references unknown organisation '{orgId}'",
                        "Persona",
                        persona.Id));
                }
            }
        }
    }

    private static void ValidateOrganisationMemberReferences(
        Canon canon,
        HashSet<string> personaIds,
        List<ValidationViolation> violations)
    {
        foreach (var org in canon.Organisations)
        {
            foreach (var personaId in org.MemberPersonaIds)
            {
                if (!personaIds.Contains(personaId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-002",
                        $"Organisation '{org.Id}' references unknown persona '{personaId}'",
                        "Organisation",
                        org.Id));
                }
            }
        }
    }

    private static void ValidateBidirectionalMembership(Canon canon, List<ValidationViolation> violations)
    {
        foreach (var persona in canon.Personas)
        {
            foreach (var orgId in persona.OrganisationIds)
            {
                var org = canon.Organisations.FirstOrDefault(o => o.Id == orgId);
                if (org is not null && !org.MemberPersonaIds.Contains(persona.Id))
                {
                    violations.Add(new ValidationViolation(
                        "VR-003",
                        $"Persona '{persona.Id}' lists organisation '{orgId}' but organisation does not list persona",
                        "Persona",
                        persona.Id));
                }
            }
        }
    }

    private static void ValidateAliases(
        Canon canon,
        HashSet<string> personaIds,
        List<ValidationViolation> violations)
    {
        var aliasTargets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var alias in canon.Aliases)
        {
            if (!personaIds.Contains(alias.PersonaId))
            {
                violations.Add(new ValidationViolation(
                    "VR-004",
                    $"Alias '{alias.Alias}' references unknown persona '{alias.PersonaId}'",
                    "AliasMap",
                    alias.Alias));
            }

            if (aliasTargets.TryGetValue(alias.Alias, out var existing))
            {
                violations.Add(new ValidationViolation(
                    "VR-004",
                    $"Alias '{alias.Alias}' maps to both '{existing}' and '{alias.PersonaId}'",
                    "AliasMap",
                    alias.Alias));
            }
            else
            {
                aliasTargets[alias.Alias] = alias.PersonaId;
            }
        }
    }

    private static void ValidateEvents(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        foreach (var evt in canon.Events)
        {
            foreach (var personaId in evt.PersonaIds)
            {
                if (!personaIds.Contains(personaId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-011",
                        $"Event '{evt.Id}' references unknown persona '{personaId}'",
                        "CanonEvent",
                        evt.Id));
                }
            }

            foreach (var organisationId in evt.OrganisationIds)
            {
                if (!organisationIds.Contains(organisationId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-011",
                        $"Event '{evt.Id}' references unknown organisation '{organisationId}'",
                        "CanonEvent",
                        evt.Id));
                }
            }
        }
    }

    private static void ValidateDeals(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        foreach (var deal in canon.Deals)
        {
            if (!string.IsNullOrWhiteSpace(deal.ContactId) && !personaIds.Contains(deal.ContactId))
            {
                violations.Add(new ValidationViolation(
                    "VR-005",
                    $"Deal '{deal.DealId}' references unknown contact '{deal.ContactId}'",
                    "Deal",
                    deal.DealId));
            }
        }
    }

    private static void ValidateCases(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        HashSet<string> eventIds,
        List<ValidationViolation> violations)
    {
        foreach (var caseRecord in canon.Cases)
        {
            if (!string.IsNullOrWhiteSpace(caseRecord.ContactId) && !personaIds.Contains(caseRecord.ContactId))
            {
                violations.Add(new ValidationViolation(
                    "VR-006",
                    $"Case '{caseRecord.CaseId}' references unknown contact '{caseRecord.ContactId}'",
                    "Case",
                    caseRecord.CaseId));
            }

            if (!string.IsNullOrWhiteSpace(caseRecord.RelatedEventId)
                && !eventIds.Contains(caseRecord.RelatedEventId))
            {
                violations.Add(new ValidationViolation(
                    "VR-012",
                    $"Case '{caseRecord.CaseId}' references unknown event '{caseRecord.RelatedEventId}'",
                    "Case",
                    caseRecord.CaseId));
            }
        }
    }

    private static void ValidateDeceasedDealOwners(Canon canon, List<ValidationViolation> violations)
    {
        var deceased = canon.Personas
            .Where(p => string.Equals(p.Status, "deceased", StringComparison.OrdinalIgnoreCase))
            .Select(p => p.Id)
            .ToHashSet();

        foreach (var deal in canon.Deals.Where(d => ActiveDealStages.Contains(d.Stage)))
        {
            if (!string.IsNullOrWhiteSpace(deal.ContactId) && deceased.Contains(deal.ContactId))
            {
                violations.Add(new ValidationViolation(
                    "VR-007",
                    $"Deceased persona '{deal.ContactId}' owns active deal '{deal.DealId}'",
                    "Deal",
                    deal.DealId));
            }
        }
    }

    private static void ValidateLegendEvents(Canon canon, List<ValidationViolation> violations)
    {
        foreach (var evt in canon.Events.Where(e =>
                     string.Equals(e.Category, "legend", StringComparison.OrdinalIgnoreCase)))
        {
            if (!evt.Description.Contains("legend", StringComparison.OrdinalIgnoreCase)
                && !evt.Description.Contains("folklore", StringComparison.OrdinalIgnoreCase)
                && !evt.Title.Contains("legend", StringComparison.OrdinalIgnoreCase))
            {
                violations.Add(new ValidationViolation(
                    "VR-008",
                    $"Legend event '{evt.Id}' lacks legend/folklore labelling in title or description",
                    "CanonEvent",
                    evt.Id));
            }
        }
    }

    private static void ValidateMinimumVolumes(Canon canon, List<ValidationViolation> violations)
    {
        if (canon.Personas.Count < 25)
        {
            violations.Add(new ValidationViolation(
                "VR-009",
                $"Minimum 25 personas required, found {canon.Personas.Count}",
                "Canon",
                "personas"));
        }

        if (canon.Organisations.Count < 10)
        {
            violations.Add(new ValidationViolation(
                "VR-009",
                $"Minimum 10 organisations required, found {canon.Organisations.Count}",
                "Canon",
                "organisations"));
        }

        if (canon.Deals.Count < 20)
        {
            violations.Add(new ValidationViolation(
                "VR-009",
                $"Minimum 20 deals required, found {canon.Deals.Count}",
                "Canon",
                "deals"));
        }

        if (canon.Cases.Count < 15)
        {
            violations.Add(new ValidationViolation(
                "VR-009",
                $"Minimum 15 cases required, found {canon.Cases.Count}",
                "Canon",
                "cases"));
        }
    }

    private static void ValidateEventDateConsistency(Canon canon, List<ValidationViolation> violations)
    {
        var personaDeathYears = canon.Personas
            .Where(p => p.DeathYear.HasValue)
            .ToDictionary(p => p.Id, p => p.DeathYear!.Value);

        foreach (var evt in canon.Events)
        {
            if (!TryParseYear(evt.Date, out var eventYear))
            {
                continue;
            }

            foreach (var personaId in evt.PersonaIds)
            {
                if (personaDeathYears.TryGetValue(personaId, out var deathYear) && eventYear > deathYear)
                {
                    violations.Add(new ValidationViolation(
                        "VR-010",
                        $"Event '{evt.Id}' ({eventYear}) occurs after persona '{personaId}' death ({deathYear})",
                        "CanonEvent",
                        evt.Id));
                }
            }
        }
    }

    private static void ValidateJoinGraph(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        var organisationsById = canon.Organisations.ToDictionary(o => o.Id);
        var dealIds = canon.Deals.Select(d => d.DealId).ToHashSet();
        var caseIds = canon.Cases.Select(c => c.CaseId).ToHashSet();

        foreach (var org in canon.Organisations)
        {
            if (string.IsNullOrWhiteSpace(org.PrimaryContactId))
            {
                continue;
            }

            if (!personaIds.Contains(org.PrimaryContactId))
            {
                violations.Add(new ValidationViolation(
                    "VR-052",
                    $"Organisation '{org.Id}' primary contact '{org.PrimaryContactId}' does not exist",
                    "Organisation",
                    org.Id));
            }
            else if (!org.MemberPersonaIds.Contains(org.PrimaryContactId))
            {
                violations.Add(new ValidationViolation(
                    "VR-052",
                    $"Organisation '{org.Id}' primary contact '{org.PrimaryContactId}' is not a member",
                    "Organisation",
                    org.Id));
            }
        }

        foreach (var deal in canon.Deals)
        {
            ValidatePipelineAccount(
                deal.AccountId,
                organisationIds,
                "Deal",
                deal.DealId,
                violations);

            ValidatePipelineMainContact(
                deal.ContactId,
                deal.AccountId,
                organisationsById,
                personaIds,
                "Deal",
                deal.DealId,
                violations);

            ValidateStakeholderContacts(
                deal.StakeholderContactIds,
                deal.ContactId,
                personaIds,
                "Deal",
                deal.DealId,
                violations);
        }

        foreach (var caseRecord in canon.Cases)
        {
            ValidatePipelineAccount(
                caseRecord.AccountId,
                organisationIds,
                "Case",
                caseRecord.CaseId,
                violations);

            ValidatePipelineMainContact(
                caseRecord.ContactId,
                caseRecord.AccountId,
                organisationsById,
                personaIds,
                "Case",
                caseRecord.CaseId,
                violations);

            ValidateStakeholderContacts(
                caseRecord.StakeholderContactIds,
                caseRecord.ContactId,
                personaIds,
                "Case",
                caseRecord.CaseId,
                violations);
        }

        foreach (var project in canon.Projects)
        {
            ValidatePipelineAccount(
                project.OrganisationId,
                organisationIds,
                "Project",
                project.Id,
                violations);

            ValidatePipelineMainContact(
                project.ContactId,
                project.OrganisationId,
                organisationsById,
                personaIds,
                "Project",
                project.Id,
                violations);

            ValidateStakeholderContacts(
                project.StakeholderContactIds,
                project.ContactId,
                personaIds,
                "Project",
                project.Id,
                violations);

            if (!string.IsNullOrWhiteSpace(project.DealId) && !dealIds.Contains(project.DealId))
            {
                violations.Add(new ValidationViolation(
                    "VR-056",
                    $"Project '{project.Id}' references unknown deal '{project.DealId}'",
                    "Project",
                    project.Id));
            }

            foreach (var caseId in project.CaseIds)
            {
                if (!caseIds.Contains(caseId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-056",
                        $"Project '{project.Id}' references unknown case '{caseId}'",
                        "Project",
                        project.Id));
                }
            }
        }

        foreach (var evt in canon.Events)
        {
            foreach (var dealId in evt.DealIds)
            {
                if (!dealIds.Contains(dealId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-057",
                        $"Event '{evt.Id}' references unknown deal '{dealId}'",
                        "CanonEvent",
                        evt.Id));
                }
            }

            foreach (var caseId in evt.CaseIds)
            {
                if (!caseIds.Contains(caseId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-057",
                        $"Event '{evt.Id}' references unknown case '{caseId}'",
                        "CanonEvent",
                        evt.Id));
                }
            }
        }

        ValidateNamedJoinGraphRows(canon, violations);
        ValidateAuthoredOrganisationPrimaries(canon, violations);
    }

    private static void ValidatePipelineAccount(
        string accountId,
        HashSet<string> organisationIds,
        string entityType,
        string entityId,
        List<ValidationViolation> violations)
    {
        if (string.IsNullOrWhiteSpace(accountId) || !organisationIds.Contains(accountId))
        {
            violations.Add(new ValidationViolation(
                "VR-053",
                $"{entityType} '{entityId}' references unknown or missing account '{accountId}'",
                entityType,
                entityId));
        }
    }

    private static void ValidatePipelineMainContact(
        string? contactId,
        string accountId,
        Dictionary<string, Organisation> organisationsById,
        HashSet<string> personaIds,
        string entityType,
        string entityId,
        List<ValidationViolation> violations)
    {
        if (string.IsNullOrWhiteSpace(contactId))
        {
            return;
        }

        if (!personaIds.Contains(contactId))
        {
            violations.Add(new ValidationViolation(
                "VR-054",
                $"{entityType} '{entityId}' main contact '{contactId}' does not exist",
                entityType,
                entityId));
            return;
        }

        if (!organisationsById.TryGetValue(accountId, out var organisation)
            || !organisation.MemberPersonaIds.Contains(contactId))
        {
            violations.Add(new ValidationViolation(
                "VR-054",
                $"{entityType} '{entityId}' main contact '{contactId}' is not a member of account '{accountId}'",
                entityType,
                entityId));
        }
    }

    private static void ValidateStakeholderContacts(
        IReadOnlyList<string> stakeholderContactIds,
        string? mainContactId,
        HashSet<string> personaIds,
        string entityType,
        string entityId,
        List<ValidationViolation> violations)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var stakeholderId in stakeholderContactIds)
        {
            if (!personaIds.Contains(stakeholderId))
            {
                violations.Add(new ValidationViolation(
                    "VR-055",
                    $"{entityType} '{entityId}' stakeholder '{stakeholderId}' does not exist",
                    entityType,
                    entityId));
            }

            if (!seen.Add(stakeholderId))
            {
                violations.Add(new ValidationViolation(
                    "VR-055",
                    $"{entityType} '{entityId}' has duplicate stakeholder '{stakeholderId}'",
                    entityType,
                    entityId));
            }

            if (!string.IsNullOrWhiteSpace(mainContactId)
                && string.Equals(stakeholderId, mainContactId, StringComparison.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-055",
                    $"{entityType} '{entityId}' stakeholder '{stakeholderId}' equals main contact",
                    entityType,
                    entityId));
            }
        }
    }

    private static void ValidateNamedJoinGraphRows(Canon canon, List<ValidationViolation> violations)
    {
        var deal008 = canon.Deals.FirstOrDefault(d => d.DealId == "deal-008");
        if (deal008 is null
            || deal008.AccountId != "epping-forest-authority"
            || deal008.ContactId != "william-hargreaves"
            || !deal008.StakeholderContactIds.SequenceEqual(["henry-clayton"]))
        {
            violations.Add(new ValidationViolation(
                "VR-058",
                "Deal 'deal-008' must use William Hargreaves as main and Henry Clayton as stakeholder",
                "Deal",
                "deal-008"));
        }

        var case001 = canon.Cases.FirstOrDefault(c => c.CaseId == "case-001");
        if (case001 is null
            || case001.AccountId != "brazier-legal"
            || case001.ContactId != "mary-brazier"
            || !case001.StakeholderContactIds.SequenceEqual(["dick-turpin"]))
        {
            violations.Add(new ValidationViolation(
                "VR-058",
                "Case 'case-001' must use Mary Brazier as main and Dick Turpin as stakeholder",
                "Case",
                "case-001"));
        }

        var case017 = canon.Cases.FirstOrDefault(c => c.CaseId == "case-017");
        if (case017 is null
            || case017.AccountId != "turpin-enterprises"
            || case017.ContactId != "henry-clayton"
            || !case017.StakeholderContactIds.SequenceEqual(["thomas-collier"]))
        {
            violations.Add(new ValidationViolation(
                "VR-058",
                "Case 'case-017' must use Henry Clayton as main and Thomas Collier as stakeholder",
                "Case",
                "case-017"));
        }

        var palmerVault = canon.Projects.FirstOrDefault(p => p.Id == "palmer-identity-vault");
        if (palmerVault is null
            || palmerVault.OrganisationId != "brazier-legal"
            || palmerVault.ContactId != "mary-brazier"
            || !palmerVault.StakeholderContactIds.SequenceEqual(["dick-turpin"]))
        {
            violations.Add(new ValidationViolation(
                "VR-058",
                "Project 'palmer-identity-vault' must use Mary Brazier as main and Dick Turpin as stakeholder",
                "Project",
                "palmer-identity-vault"));
        }
    }

    private static void ValidateAuthoredOrganisationPrimaries(Canon canon, List<ValidationViolation> violations)
    {
        var expectedPrimaries = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["turpin-enterprises"] = "dick-turpin",
            ["essex-gang"] = "samuel-gregory",
            ["millington-inn"] = "elizabeth-millington",
            ["york-assize-court"] = "james-smith",
            ["king-equine-trading"] = "matthew-king",
            ["brazier-legal"] = "mary-brazier",
            ["bayes-horsemanship"] = "richard-bayes",
            ["york-racing-society"] = "sarah-thornton",
            ["epping-forest-authority"] = "william-hargreaves",
            ["highway-commission"] = "robert-finch"
        };

        foreach (var (organisationId, expectedPrimary) in expectedPrimaries)
        {
            var organisation = canon.Organisations.FirstOrDefault(o => o.Id == organisationId);
            if (organisation?.PrimaryContactId != expectedPrimary)
            {
                violations.Add(new ValidationViolation(
                    "VR-058",
                    $"Organisation '{organisationId}' primary contact must be '{expectedPrimary}'",
                    "Organisation",
                    organisationId));
            }
        }
    }

    private static void ValidateAddresses(Canon canon, List<ValidationViolation> violations)
    {
        const string dickTurpinId = "dick-turpin";
        const string turpinEnterprisesId = "turpin-enterprises";
        const string blackBessId = "black-bess";
        const string elizabethMillingtonId = "elizabeth-millington";

        var doorKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var orgWithAddress3 = false;
        var personaWithAddress3 = false;

        foreach (var org in canon.Organisations)
        {
            if (!IsCompleteAddress(org.RegisteredOffice))
            {
                violations.Add(new ValidationViolation(
                    "VR-044",
                    $"Organisation '{org.Id}' is missing a complete registered office",
                    "Organisation",
                    org.Id));
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(org.RegisteredOffice.Address3))
                {
                    orgWithAddress3 = true;
                }

                var doorKey = GetDoorKey(org.RegisteredOffice);
                if (doorKeys.TryGetValue(doorKey, out var existingOrgId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-049",
                        $"Organisation '{org.Id}' shares the same premises as '{existingOrgId}'",
                        "Organisation",
                        org.Id));
                }
                else
                {
                    doorKeys[doorKey] = org.Id;
                }
            }
        }

        var addressedPersonaCount = 0;
        string? dickTurpinDoorKey = null;
        var turpinEnterprises = canon.Organisations.FirstOrDefault(o => o.Id == turpinEnterprisesId);
        string? turpinEnterprisesDoorKey = turpinEnterprises is not null
            && IsCompleteAddress(turpinEnterprises.RegisteredOffice)
            ? GetDoorKey(turpinEnterprises.RegisteredOffice)
            : null;

        foreach (var persona in canon.Personas)
        {
            if (persona.Address is null)
            {
                continue;
            }

            if (!IsCompleteAddress(persona.Address))
            {
                violations.Add(new ValidationViolation(
                    "VR-045",
                    $"Persona '{persona.Id}' has an incomplete address",
                    "Persona",
                    persona.Id));
            }
            else
            {
                addressedPersonaCount++;

                if (!string.IsNullOrWhiteSpace(persona.Address.Address3))
                {
                    personaWithAddress3 = true;
                }

                if (persona.Id == dickTurpinId)
                {
                    dickTurpinDoorKey = GetDoorKey(persona.Address);
                }
            }
        }

        var dickTurpin = canon.Personas.FirstOrDefault(p => p.Id == dickTurpinId);
        if (dickTurpin?.Address is null || !IsCompleteAddress(dickTurpin.Address))
        {
            violations.Add(new ValidationViolation(
                "VR-046",
                $"Persona '{dickTurpinId}' requires a complete mailing address",
                "Persona",
                dickTurpinId));
        }

        foreach (var personaId in new[] { blackBessId, elizabethMillingtonId })
        {
            var persona = canon.Personas.FirstOrDefault(p => p.Id == personaId);
            if (persona?.Address is not null)
            {
                violations.Add(new ValidationViolation(
                    "VR-047",
                    $"Persona '{personaId}' must not have a mailing address",
                    "Persona",
                    personaId));
            }
        }

        if (addressedPersonaCount != 3)
        {
            violations.Add(new ValidationViolation(
                "VR-048",
                $"Exactly three personas must have a mailing address, found {addressedPersonaCount}",
                "Persona",
                "personas"));
        }

        if (dickTurpinDoorKey is not null
            && turpinEnterprisesDoorKey is not null
            && string.Equals(dickTurpinDoorKey, turpinEnterprisesDoorKey, StringComparison.OrdinalIgnoreCase))
        {
            violations.Add(new ValidationViolation(
                "VR-050",
                $"Persona '{dickTurpinId}' shares the same premises as organisation '{turpinEnterprisesId}'",
                "Persona",
                dickTurpinId));
        }

        if (!orgWithAddress3 || !personaWithAddress3)
        {
            violations.Add(new ValidationViolation(
                "VR-051",
                "At least one organisation and one persona address must include a third address line",
                "Address",
                "address3"));
        }
    }

    public static bool IsCompleteAddress(Address? address) =>
        address is not null
        && !string.IsNullOrWhiteSpace(address.Address1)
        && !string.IsNullOrWhiteSpace(address.Town)
        && !string.IsNullOrWhiteSpace(address.Postcode)
        && !string.IsNullOrWhiteSpace(address.Country)
        && IsUnitedKingdom(address.Country)
        && IsValidUkPostcode(address.Postcode);

    internal static bool IsUnitedKingdom(string country) =>
        string.Equals(country.Trim(), "United Kingdom", StringComparison.OrdinalIgnoreCase);

    internal static bool IsValidUkPostcode(string postcode) =>
        UkPostcodeRegex().IsMatch(postcode.Trim());

    internal static string GetDoorKey(Address address) =>
        $"{address.Address1.Trim()}\u001f{address.Postcode.Trim()}";

    private static void ValidateCatalogue(Canon canon, List<ValidationViolation> violations)
    {
        ValidateTaxRates(canon, violations);
        ValidateProducts(canon, violations);
        ValidateOrganisationRoles(canon, violations);
        ValidateNamedOrganisationHats(canon, violations);
    }

    private static readonly HashSet<string> AllowedOrganisationRoles = new(StringComparer.Ordinal)
    {
        "customer", "supplier", "partner"
    };

    private static readonly Dictionary<string, decimal> RequiredTaxRates = new(StringComparer.Ordinal)
    {
        ["tax-standard"] = 20m,
        ["tax-reduced"] = 5m,
        ["tax-zero"] = 0m,
        ["tax-exempt"] = 0m
    };

    private static readonly HashSet<string> AllowedProductStatuses = new(StringComparer.Ordinal)
    {
        "active", "discontinued"
    };

    private static readonly HashSet<string> AllowedUnitOfMeasures = new(StringComparer.Ordinal)
    {
        "hour", "day", "each", "retainer-month"
    };

    private static void ValidateTaxRates(Canon canon, List<ValidationViolation> violations)
    {
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var taxRate in canon.TaxRates)
        {
            if (!seenIds.Add(taxRate.TaxRateId))
            {
                violations.Add(new ValidationViolation(
                    "VR-060",
                    $"Duplicate tax rate id '{taxRate.TaxRateId}'",
                    "TaxRate",
                    taxRate.TaxRateId));
            }
        }

        if (canon.TaxRates.Count != RequiredTaxRates.Count)
        {
            violations.Add(new ValidationViolation(
                "VR-060",
                $"Expected exactly {RequiredTaxRates.Count} UK VAT tax rates, found {canon.TaxRates.Count}",
                "Canon",
                "taxRates"));
        }

        foreach (var (expectedId, expectedPercentage) in RequiredTaxRates)
        {
            var taxRate = canon.TaxRates.FirstOrDefault(t => t.TaxRateId == expectedId);
            if (taxRate is null)
            {
                violations.Add(new ValidationViolation(
                    "VR-060",
                    $"Missing required tax rate '{expectedId}'",
                    "TaxRate",
                    expectedId));
                continue;
            }

            if (taxRate.Percentage != expectedPercentage)
            {
                violations.Add(new ValidationViolation(
                    "VR-060",
                    $"Tax rate '{expectedId}' must be {expectedPercentage}%, found {taxRate.Percentage}%",
                    "TaxRate",
                    expectedId));
            }
        }
    }

    private static void ValidateProducts(Canon canon, List<ValidationViolation> violations)
    {
        if (canon.Products.Count < 10)
        {
            violations.Add(new ValidationViolation(
                "VR-061",
                $"Expected at least 10 products, found {canon.Products.Count}",
                "Canon",
                "products"));
        }

        var taxRateIds = canon.TaxRates.Select(t => t.TaxRateId).ToHashSet(StringComparer.Ordinal);
        var seenProductIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var product in canon.Products)
        {
            if (!seenProductIds.Add(product.ProductId))
            {
                violations.Add(new ValidationViolation(
                    "VR-061",
                    $"Duplicate product id '{product.ProductId}'",
                    "Product",
                    product.ProductId));
            }

            if (string.IsNullOrWhiteSpace(product.Name)
                || string.IsNullOrWhiteSpace(product.Description)
                || string.IsNullOrWhiteSpace(product.UnitOfMeasure)
                || string.IsNullOrWhiteSpace(product.Status))
            {
                violations.Add(new ValidationViolation(
                    "VR-061",
                    $"Product '{product.ProductId}' is missing required catalogue fields",
                    "Product",
                    product.ProductId));
            }

            if (product.UnitPrice < 0)
            {
                violations.Add(new ValidationViolation(
                    "VR-061",
                    $"Product '{product.ProductId}' unit price must be zero or greater",
                    "Product",
                    product.ProductId));
            }

            if (!AllowedUnitOfMeasures.Contains(product.UnitOfMeasure))
            {
                violations.Add(new ValidationViolation(
                    "VR-061",
                    $"Product '{product.ProductId}' has invalid unit of measure '{product.UnitOfMeasure}'",
                    "Product",
                    product.ProductId));
            }

            if (!AllowedProductStatuses.Contains(product.Status))
            {
                violations.Add(new ValidationViolation(
                    "VR-061",
                    $"Product '{product.ProductId}' has invalid status '{product.Status}'",
                    "Product",
                    product.ProductId));
            }

            if (!taxRateIds.Contains(product.TaxRateId))
            {
                violations.Add(new ValidationViolation(
                    "VR-062",
                    $"Product '{product.ProductId}' references unknown tax rate '{product.TaxRateId}'",
                    "Product",
                    product.ProductId));
            }
        }
    }

    private static void ValidateOrganisationRoles(Canon canon, List<ValidationViolation> violations)
    {
        foreach (var organisation in canon.Organisations)
        {
            var seenRoles = new HashSet<string>(StringComparer.Ordinal);
            foreach (var role in organisation.Roles)
            {
                if (!AllowedOrganisationRoles.Contains(role))
                {
                    violations.Add(new ValidationViolation(
                        "VR-063",
                        $"Organisation '{organisation.Id}' has invalid role '{role}'",
                        "Organisation",
                        organisation.Id));
                }

                if (!seenRoles.Add(role))
                {
                    violations.Add(new ValidationViolation(
                        "VR-063",
                        $"Organisation '{organisation.Id}' has duplicate role '{role}'",
                        "Organisation",
                        organisation.Id));
                }
            }
        }

        var turpin = canon.Organisations.FirstOrDefault(o => o.Id == "turpin-enterprises");
        if (turpin is not null && turpin.Roles.Count > 0)
        {
            violations.Add(new ValidationViolation(
                "VR-063",
                "Organisation 'turpin-enterprises' must have no commercial roles (implicit home books)",
                "Organisation",
                "turpin-enterprises"));
        }
    }

    private static void ValidateNamedOrganisationHats(Canon canon, List<ValidationViolation> violations)
    {
        RequireRole(canon, "king-equine-trading", "supplier", violations);
        RequireRole(canon, "brazier-legal", "partner", violations);
        RequireRole(canon, "brazier-legal", "supplier", violations);
        RequireRole(canon, "york-assize-court", "partner", violations);
    }

    private static void RequireRole(
        Canon canon,
        string organisationId,
        string role,
        List<ValidationViolation> violations)
    {
        var organisation = canon.Organisations.FirstOrDefault(o => o.Id == organisationId);
        if (organisation is null)
        {
            violations.Add(new ValidationViolation(
                "VR-064",
                $"Organisation '{organisationId}' must include role '{role}'",
                "Organisation",
                organisationId));
            return;
        }

        if (!organisation.Roles.Contains(role, StringComparer.Ordinal))
        {
            violations.Add(new ValidationViolation(
                "VR-064",
                $"Organisation '{organisationId}' must include role '{role}'",
                "Organisation",
                organisationId));
        }
    }

    private void ValidateTone(Canon canon, List<ValidationViolation> violations)
    {
        var toneValidator = new ToneValidator();
        violations.AddRange(toneValidator.ValidateCanon(canon));
    }

    private static readonly HashSet<string> AllowedLeadStatuses = new(StringComparer.Ordinal)
    {
        "New", "Contacted", "Qualified", "Disqualified", "Converted"
    };

    private static readonly HashSet<string> AllowedLeadSources = new(StringComparer.Ordinal)
    {
        "Web", "Referral", "Event", "Cold outreach", "Tender"
    };

    private static readonly HashSet<string> AllowedLeadRatings = new(StringComparer.Ordinal)
    {
        "Hot", "Warm", "Cold"
    };

    private static readonly HashSet<string> AllowedActivityTypes = new(StringComparer.Ordinal)
    {
        "Call", "Email", "Meeting", "Task", "Note"
    };

    private static readonly HashSet<string> AllowedActivityStatuses = new(StringComparer.Ordinal)
    {
        "Open", "Completed", "Cancelled"
    };

    private static readonly HashSet<string> AllowedRegardingTypes = new(StringComparer.Ordinal)
    {
        "contact", "deal", "case", "lead", "invoice", "bill", "quote", "salesOrder"
    };

    private static readonly HashSet<string> DurationAllowedActivityTypes = new(StringComparer.Ordinal)
    {
        "Call", "Meeting"
    };

    private const int MaxActivitySubjectLength = 120;
    private const int MaxActivityDescriptionLength = 500;
    private const int MaxActivityDurationMinutes = 480;

    private static readonly HashSet<string> AllowedQuoteStatuses = new(StringComparer.Ordinal)
    {
        "Draft", "Sent", "Accepted", "Declined", "Expired"
    };

    [GeneratedRegex(@"^QUO-\d{4}-\d{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex QuoteNumberPattern();

    private static void ValidateQuotes(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        var organisationsById = canon.Organisations.ToDictionary(o => o.Id);
        var dealsById = canon.Deals.ToDictionary(d => d.DealId);
        var projectsById = canon.Projects.ToDictionary(p => p.Id);
        var productIds = canon.Products.Select(p => p.ProductId).ToHashSet(StringComparer.Ordinal);
        var taxRatesById = canon.TaxRates.ToDictionary(t => t.TaxRateId);

        var seenQuoteIds = new HashSet<string>(StringComparer.Ordinal);
        var seenQuoteNumbers = new HashSet<string>(StringComparer.Ordinal);
        var dealIdCounts = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var quote in canon.Quotes)
        {
            if (!seenQuoteIds.Add(quote.QuoteId))
            {
                violations.Add(new ValidationViolation(
                    "VR-068",
                    $"Duplicate quote id '{quote.QuoteId}'",
                    "Quote",
                    quote.QuoteId));
            }

            if (!seenQuoteNumbers.Add(quote.QuoteNumber))
            {
                violations.Add(new ValidationViolation(
                    "VR-068",
                    $"Duplicate quote number '{quote.QuoteNumber}'",
                    "Quote",
                    quote.QuoteId));
            }

            if (!QuoteNumberPattern().IsMatch(quote.QuoteNumber))
            {
                violations.Add(new ValidationViolation(
                    "VR-068",
                    $"Quote number '{quote.QuoteNumber}' must match QUO-YYYY-nnnn",
                    "Quote",
                    quote.QuoteId));
            }

            if (!AllowedQuoteStatuses.Contains(quote.Status))
            {
                violations.Add(new ValidationViolation(
                    "VR-074",
                    $"Quote status '{quote.Status}' is not allowed",
                    "Quote",
                    quote.QuoteId));
            }

            if (!string.Equals(quote.Currency, "GBP", StringComparison.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-074",
                    $"Quote currency '{quote.Currency}' must be GBP",
                    "Quote",
                    quote.QuoteId));
            }

            if (quote.Lines.Count < 2 || quote.Lines.Count > 5)
            {
                violations.Add(new ValidationViolation(
                    "VR-074",
                    $"Quote '{quote.QuoteId}' must have between 2 and 5 lines, found {quote.Lines.Count}",
                    "Quote",
                    quote.QuoteId));
            }

            if (!organisationIds.Contains(quote.AccountId))
            {
                violations.Add(new ValidationViolation(
                    "VR-069",
                    $"Quote '{quote.QuoteId}' references unknown account '{quote.AccountId}'",
                    "Quote",
                    quote.QuoteId));
            }
            else if (!organisationsById[quote.AccountId].Roles.Contains("customer", StringComparer.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-069",
                    $"Quote '{quote.QuoteId}' account '{quote.AccountId}' must include customer role",
                    "Quote",
                    quote.QuoteId));
            }

            ValidateQuoteMainContact(
                quote.ContactId,
                quote.AccountId,
                organisationsById,
                personaIds,
                quote.QuoteId,
                violations);

            if (!string.IsNullOrWhiteSpace(quote.DealId))
            {
                if (!dealsById.TryGetValue(quote.DealId, out var deal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-071",
                        $"Quote '{quote.QuoteId}' references unknown deal '{quote.DealId}'",
                        "Quote",
                        quote.QuoteId));
                }
                else if (!string.Equals(deal.AccountId, quote.AccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-071",
                        $"Quote '{quote.QuoteId}' deal '{quote.DealId}' belongs to a different account",
                        "Quote",
                        quote.QuoteId));
                }

                dealIdCounts.TryGetValue(quote.DealId, out var count);
                dealIdCounts[quote.DealId] = count + 1;
            }

            if (!string.IsNullOrWhiteSpace(quote.ProjectId) && !projectsById.ContainsKey(quote.ProjectId))
            {
                violations.Add(new ValidationViolation(
                    "VR-071",
                    $"Quote '{quote.QuoteId}' references unknown project '{quote.ProjectId}'",
                    "Quote",
                    quote.QuoteId));
            }

            ValidateQuoteMoney(quote, taxRatesById, productIds, projectsById, violations);
        }

        if (canon.Quotes.Count < 8)
        {
            violations.Add(new ValidationViolation(
                "VR-068",
                $"Minimum 8 quotes required, found {canon.Quotes.Count}",
                "Quote",
                "quotes"));
        }

        if (!dealIdCounts.Values.Any(count => count >= 2))
        {
            violations.Add(new ValidationViolation(
                "VR-071",
                "At least two quotes must share the same dealId",
                "Quote",
                "quotes"));
        }
    }

    private static void ValidateQuoteMainContact(
        string? contactId,
        string accountId,
        Dictionary<string, Organisation> organisationsById,
        HashSet<string> personaIds,
        string entityId,
        List<ValidationViolation> violations,
        string contactRule = "VR-070",
        string entityType = "Quote")
    {
        if (string.IsNullOrWhiteSpace(contactId))
        {
            return;
        }

        if (!personaIds.Contains(contactId))
        {
            violations.Add(new ValidationViolation(
                contactRule,
                $"{entityType} '{entityId}' contact '{contactId}' does not exist",
                entityType,
                entityId));
            return;
        }

        if (!organisationsById.TryGetValue(accountId, out var organisation)
            || !organisation.MemberPersonaIds.Contains(contactId))
        {
            violations.Add(new ValidationViolation(
                contactRule,
                $"{entityType} '{entityId}' contact '{contactId}' is not a member of account '{accountId}'",
                entityType,
                entityId));
        }
    }

    private static void ValidateQuoteMoney(
        Quote quote,
        Dictionary<string, TaxRate> taxRatesById,
        HashSet<string> productIds,
        Dictionary<string, Project> projectsById,
        List<ValidationViolation> violations)
    {
        if (!TryCompareDates(quote.IssueDate, quote.ExpiryDate, out var dateOrder) || dateOrder > 0)
        {
            violations.Add(new ValidationViolation(
                "VR-073",
                $"Quote '{quote.QuoteId}' expiryDate must be on or after issueDate",
                "Quote",
                quote.QuoteId));
        }

        decimal computedSubtotal = 0;
        decimal computedTaxTotal = 0;

        foreach (var line in quote.Lines)
        {
            var expectedLineTotal = line.Quantity * line.UnitPrice;
            if (line.LineTotal != expectedLineTotal)
            {
                violations.Add(new ValidationViolation(
                    "VR-073",
                    $"Quote '{quote.QuoteId}' line total {line.LineTotal} does not equal quantity × unitPrice ({expectedLineTotal})",
                    "Quote",
                    quote.QuoteId));
            }

            if (!taxRatesById.TryGetValue(line.TaxRateId, out var taxRate))
            {
                violations.Add(new ValidationViolation(
                    "VR-072",
                    $"Quote '{quote.QuoteId}' line references unknown tax rate '{line.TaxRateId}'",
                    "Quote",
                    quote.QuoteId));
            }
            else
            {
                computedTaxTotal += RoundQuoteLineTax(line.LineTotal, taxRate.Percentage);
            }

            if (!string.IsNullOrWhiteSpace(line.ProductId) && !productIds.Contains(line.ProductId))
            {
                violations.Add(new ValidationViolation(
                    "VR-072",
                    $"Quote '{quote.QuoteId}' line references unknown product '{line.ProductId}'",
                    "Quote",
                    quote.QuoteId));
            }

            if (!string.IsNullOrWhiteSpace(line.ProjectId))
            {
                if (!projectsById.TryGetValue(line.ProjectId, out var project))
                {
                    violations.Add(new ValidationViolation(
                        "VR-072",
                        $"Quote '{quote.QuoteId}' line references unknown project '{line.ProjectId}'",
                        "Quote",
                        quote.QuoteId));
                }
                else if (!string.Equals(project.OrganisationId, quote.AccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-072",
                        $"Quote '{quote.QuoteId}' line project '{line.ProjectId}' is not sponsored by account '{quote.AccountId}'",
                        "Quote",
                        quote.QuoteId));
                }
            }
        }

        computedSubtotal = quote.Lines.Sum(l => l.LineTotal);
        var computedTotal = computedSubtotal + computedTaxTotal;

        if (quote.Subtotal != computedSubtotal)
        {
            violations.Add(new ValidationViolation(
                "VR-073",
                $"Quote '{quote.QuoteId}' subtotal {quote.Subtotal} does not equal sum of line totals ({computedSubtotal})",
                "Quote",
                quote.QuoteId));
        }

        if (quote.TaxTotal != computedTaxTotal)
        {
            violations.Add(new ValidationViolation(
                "VR-073",
                $"Quote '{quote.QuoteId}' taxTotal {quote.TaxTotal} does not equal computed tax ({computedTaxTotal})",
                "Quote",
                quote.QuoteId));
        }

        if (quote.Total != computedTotal)
        {
            violations.Add(new ValidationViolation(
                "VR-073",
                $"Quote '{quote.QuoteId}' total {quote.Total} does not equal subtotal + tax ({computedTotal})",
                "Quote",
                quote.QuoteId));
        }
    }

    private static decimal RoundQuoteLineTax(decimal lineTotal, decimal taxPercentage) =>
        Math.Round(lineTotal * taxPercentage / 100m, 2, MidpointRounding.AwayFromZero);

    private static readonly HashSet<string> AllowedInvoiceStatuses = new(StringComparer.Ordinal)
    {
        "Draft", "Authorised", "Paid", "Overdue", "Void"
    };

    private static readonly HashSet<string> AllowedPaymentMethods = new(StringComparer.Ordinal)
    {
        "Bank transfer", "Card", "Cash", "Cheque", "Direct debit"
    };

    [GeneratedRegex(@"^INV-\d{4}-\d{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex InvoiceNumberPattern();

    [GeneratedRegex(@"^SO-\d{4}-\d{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex SalesOrderNumberPattern();

    [GeneratedRegex(@"^BILL-\d{4}-\d{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex BillNumberPattern();

    [GeneratedRegex(@"^CRN-\d{4}-\d{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex CreditNoteNumberPattern();

    private static readonly HashSet<string> AllowedSalesOrderStatuses = new(StringComparer.Ordinal)
    {
        "Draft", "Confirmed", "Fulfilled", "Cancelled"
    };

    private static readonly HashSet<string> AllowedBillStatuses = new(StringComparer.Ordinal)
    {
        "Draft", "Authorised", "Paid", "Overdue"
    };

    private static void ValidateInvoices(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        var organisationsById = canon.Organisations.ToDictionary(o => o.Id);
        var dealsById = canon.Deals.ToDictionary(d => d.DealId);
        var casesById = canon.Cases.ToDictionary(c => c.CaseId);
        var projectsById = canon.Projects.ToDictionary(p => p.Id);
        var quotesById = canon.Quotes.ToDictionary(q => q.QuoteId);
        var salesOrdersById = canon.SalesOrders.ToDictionary(s => s.SalesOrderId);
        var productIds = canon.Products.Select(p => p.ProductId).ToHashSet(StringComparer.Ordinal);
        var taxRatesById = canon.TaxRates.ToDictionary(t => t.TaxRateId);
        var paymentsByInvoice = canon.Payments
            .Where(p => !string.IsNullOrWhiteSpace(p.InvoiceId))
            .GroupBy(p => p.InvoiceId!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var seenInvoiceIds = new HashSet<string>(StringComparer.Ordinal);
        var seenInvoiceNumbers = new HashSet<string>(StringComparer.Ordinal);
        var hasOverdue = false;

        foreach (var invoice in canon.Invoices)
        {
            if (!seenInvoiceIds.Add(invoice.InvoiceId))
            {
                violations.Add(new ValidationViolation(
                    "VR-075",
                    $"Duplicate invoice id '{invoice.InvoiceId}'",
                    "Invoice",
                    invoice.InvoiceId));
            }

            if (!seenInvoiceNumbers.Add(invoice.InvoiceNumber))
            {
                violations.Add(new ValidationViolation(
                    "VR-075",
                    $"Duplicate invoice number '{invoice.InvoiceNumber}'",
                    "Invoice",
                    invoice.InvoiceId));
            }

            if (!InvoiceNumberPattern().IsMatch(invoice.InvoiceNumber))
            {
                violations.Add(new ValidationViolation(
                    "VR-075",
                    $"Invoice number '{invoice.InvoiceNumber}' must match INV-YYYY-nnnn",
                    "Invoice",
                    invoice.InvoiceId));
            }

            if (!AllowedInvoiceStatuses.Contains(invoice.Status))
            {
                violations.Add(new ValidationViolation(
                    "VR-080",
                    $"Invoice status '{invoice.Status}' is not allowed",
                    "Invoice",
                    invoice.InvoiceId));
            }

            if (!string.Equals(invoice.Currency, "GBP", StringComparison.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-080",
                    $"Invoice currency '{invoice.Currency}' must be GBP",
                    "Invoice",
                    invoice.InvoiceId));
            }

            if (invoice.Lines.Count < 2 || invoice.Lines.Count > 5)
            {
                violations.Add(new ValidationViolation(
                    "VR-080",
                    $"Invoice '{invoice.InvoiceId}' must have between 2 and 5 lines, found {invoice.Lines.Count}",
                    "Invoice",
                    invoice.InvoiceId));
            }

            if (!organisationIds.Contains(invoice.AccountId))
            {
                violations.Add(new ValidationViolation(
                    "VR-076",
                    $"Invoice '{invoice.InvoiceId}' references unknown account '{invoice.AccountId}'",
                    "Invoice",
                    invoice.InvoiceId));
            }
            else if (!organisationsById[invoice.AccountId].Roles.Contains("customer", StringComparer.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-076",
                    $"Invoice '{invoice.InvoiceId}' account '{invoice.AccountId}' must include customer role",
                    "Invoice",
                    invoice.InvoiceId));
            }

            ValidateQuoteMainContact(
                invoice.ContactId,
                invoice.AccountId,
                organisationsById,
                personaIds,
                invoice.InvoiceId,
                violations,
                contactRule: "VR-077",
                entityType: "Invoice");

            if (!string.IsNullOrWhiteSpace(invoice.DealId))
            {
                if (!dealsById.TryGetValue(invoice.DealId, out var deal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-077",
                        $"Invoice '{invoice.InvoiceId}' references unknown deal '{invoice.DealId}'",
                        "Invoice",
                        invoice.InvoiceId));
                }
                else if (!string.Equals(deal.AccountId, invoice.AccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-077",
                        $"Invoice '{invoice.InvoiceId}' deal '{invoice.DealId}' belongs to a different account",
                        "Invoice",
                        invoice.InvoiceId));
                }
            }

            if (!string.IsNullOrWhiteSpace(invoice.CaseId))
            {
                if (string.Equals(invoice.CaseId, "case-011", StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-077",
                        $"Invoice '{invoice.InvoiceId}' must not reference case-011 (AP dispute belongs on a bill)",
                        "Invoice",
                        invoice.InvoiceId));
                }
                else if (!casesById.ContainsKey(invoice.CaseId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-077",
                        $"Invoice '{invoice.InvoiceId}' references unknown case '{invoice.CaseId}'",
                        "Invoice",
                        invoice.InvoiceId));
                }
            }

            if (!string.IsNullOrWhiteSpace(invoice.ProjectId))
            {
                if (!projectsById.TryGetValue(invoice.ProjectId, out var headerProject))
                {
                    violations.Add(new ValidationViolation(
                        "VR-077",
                        $"Invoice '{invoice.InvoiceId}' references unknown project '{invoice.ProjectId}'",
                        "Invoice",
                        invoice.InvoiceId));
                }
                else if (!string.Equals(headerProject.OrganisationId, invoice.AccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-077",
                        $"Invoice '{invoice.InvoiceId}' project '{invoice.ProjectId}' is not sponsored by account '{invoice.AccountId}'",
                        "Invoice",
                        invoice.InvoiceId));
                }
            }

            ValidateInvoiceMoney(
                invoice,
                taxRatesById,
                productIds,
                projectsById,
                quotesById,
                salesOrdersById,
                violations);

            if (!TryCompareDates(invoice.IssueDate, invoice.DueDate, out var dateOrder) || dateOrder > 0)
            {
                violations.Add(new ValidationViolation(
                    "VR-079",
                    $"Invoice '{invoice.InvoiceId}' dueDate must be on or after issueDate",
                    "Invoice",
                    invoice.InvoiceId));
            }

            paymentsByInvoice.TryGetValue(invoice.InvoiceId, out var paidAmount);
            var expectedAmountDue = string.Equals(invoice.Status, "Void", StringComparison.Ordinal)
                ? 0m
                : Math.Max(0m, invoice.Total - paidAmount);

            if (invoice.AmountDue != expectedAmountDue)
            {
                violations.Add(new ValidationViolation(
                    "VR-079",
                    $"Invoice '{invoice.InvoiceId}' amountDue {invoice.AmountDue} does not equal total minus payments ({expectedAmountDue})",
                    "Invoice",
                    invoice.InvoiceId));
            }

            if (string.Equals(invoice.Status, "Paid", StringComparison.Ordinal)
                && (invoice.AmountDue != 0 || paidAmount != invoice.Total))
            {
                violations.Add(new ValidationViolation(
                    "VR-080",
                    $"Invoice '{invoice.InvoiceId}' status Paid requires amountDue 0 and payments totalling the invoice total",
                    "Invoice",
                    invoice.InvoiceId));
            }
            else if (string.Equals(invoice.Status, "Overdue", StringComparison.Ordinal)
                     && invoice.AmountDue <= 0)
            {
                violations.Add(new ValidationViolation(
                    "VR-080",
                    $"Invoice '{invoice.InvoiceId}' status Overdue requires amountDue greater than 0",
                    "Invoice",
                    invoice.InvoiceId));
            }
            else if (string.Equals(invoice.Status, "Draft", StringComparison.Ordinal)
                     && paidAmount > 0)
            {
                violations.Add(new ValidationViolation(
                    "VR-080",
                    $"Invoice '{invoice.InvoiceId}' status Draft must not have payments",
                    "Invoice",
                    invoice.InvoiceId));
            }
            else if (string.Equals(invoice.Status, "Void", StringComparison.Ordinal)
                     && paidAmount > 0)
            {
                violations.Add(new ValidationViolation(
                    "VR-080",
                    $"Invoice '{invoice.InvoiceId}' status Void must not have payments",
                    "Invoice",
                    invoice.InvoiceId));
            }

            if (string.Equals(invoice.Status, "Overdue", StringComparison.Ordinal))
            {
                hasOverdue = true;
            }
        }

        if (canon.Invoices.Count < 12)
        {
            violations.Add(new ValidationViolation(
                "VR-075",
                $"Minimum 12 invoices required, found {canon.Invoices.Count}",
                "Invoice",
                "invoices"));
        }

        if (!hasOverdue)
        {
            violations.Add(new ValidationViolation(
                "VR-080",
                "At least one invoice must have status Overdue",
                "Invoice",
                "invoices"));
        }
    }

    private static void ValidateInvoiceMoney(
        Invoice invoice,
        Dictionary<string, TaxRate> taxRatesById,
        HashSet<string> productIds,
        Dictionary<string, Project> projectsById,
        Dictionary<string, Quote> quotesById,
        Dictionary<string, SalesOrder> salesOrdersById,
        List<ValidationViolation> violations)
    {
        decimal computedTaxTotal = 0;

        foreach (var line in invoice.Lines)
        {
            var expectedLineTotal = line.Quantity * line.UnitPrice;
            if (line.LineTotal != expectedLineTotal)
            {
                violations.Add(new ValidationViolation(
                    "VR-078",
                    $"Invoice '{invoice.InvoiceId}' line total {line.LineTotal} does not equal quantity × unitPrice ({expectedLineTotal})",
                    "Invoice",
                    invoice.InvoiceId));
            }

            if (!taxRatesById.TryGetValue(line.TaxRateId, out var taxRate))
            {
                violations.Add(new ValidationViolation(
                    "VR-078",
                    $"Invoice '{invoice.InvoiceId}' line references unknown tax rate '{line.TaxRateId}'",
                    "Invoice",
                    invoice.InvoiceId));
            }
            else
            {
                computedTaxTotal += RoundQuoteLineTax(line.LineTotal, taxRate.Percentage);
            }

            if (!string.IsNullOrWhiteSpace(line.ProductId) && !productIds.Contains(line.ProductId))
            {
                violations.Add(new ValidationViolation(
                    "VR-078",
                    $"Invoice '{invoice.InvoiceId}' line references unknown product '{line.ProductId}'",
                    "Invoice",
                    invoice.InvoiceId));
            }

            if (!string.IsNullOrWhiteSpace(line.ProjectId))
            {
                if (!projectsById.TryGetValue(line.ProjectId, out var project))
                {
                    violations.Add(new ValidationViolation(
                        "VR-078",
                        $"Invoice '{invoice.InvoiceId}' line references unknown project '{line.ProjectId}'",
                        "Invoice",
                        invoice.InvoiceId));
                }
                else if (!string.Equals(project.OrganisationId, invoice.AccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-078",
                        $"Invoice '{invoice.InvoiceId}' line project '{line.ProjectId}' is not sponsored by account '{invoice.AccountId}'",
                        "Invoice",
                        invoice.InvoiceId));
                }
            }

            if (!string.IsNullOrWhiteSpace(line.QuoteId))
            {
                if (!quotesById.TryGetValue(line.QuoteId, out var quote))
                {
                    violations.Add(new ValidationViolation(
                        "VR-078",
                        $"Invoice '{invoice.InvoiceId}' line references unknown quote '{line.QuoteId}'",
                        "Invoice",
                        invoice.InvoiceId));
                }
                else if (!string.Equals(quote.AccountId, invoice.AccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-078",
                        $"Invoice '{invoice.InvoiceId}' line quote '{line.QuoteId}' belongs to a different account",
                        "Invoice",
                        invoice.InvoiceId));
                }
            }

            if (!string.IsNullOrWhiteSpace(line.SalesOrderId))
            {
                if (!salesOrdersById.TryGetValue(line.SalesOrderId, out var salesOrder))
                {
                    violations.Add(new ValidationViolation(
                        "VR-078",
                        $"Invoice '{invoice.InvoiceId}' line references unknown sales order '{line.SalesOrderId}'",
                        "Invoice",
                        invoice.InvoiceId));
                }
                else if (!string.Equals(salesOrder.AccountId, invoice.AccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-078",
                        $"Invoice '{invoice.InvoiceId}' line sales order '{line.SalesOrderId}' belongs to a different account",
                        "Invoice",
                        invoice.InvoiceId));
                }
            }
        }

        var computedSubtotal = invoice.Lines.Sum(l => l.LineTotal);
        var computedTotal = computedSubtotal + computedTaxTotal;

        if (invoice.Subtotal != computedSubtotal)
        {
            violations.Add(new ValidationViolation(
                "VR-078",
                $"Invoice '{invoice.InvoiceId}' subtotal {invoice.Subtotal} does not equal sum of line totals ({computedSubtotal})",
                "Invoice",
                invoice.InvoiceId));
        }

        if (invoice.TaxTotal != computedTaxTotal)
        {
            violations.Add(new ValidationViolation(
                "VR-078",
                $"Invoice '{invoice.InvoiceId}' taxTotal {invoice.TaxTotal} does not equal computed tax ({computedTaxTotal})",
                "Invoice",
                invoice.InvoiceId));
        }

        if (invoice.Total != computedTotal)
        {
            violations.Add(new ValidationViolation(
                "VR-078",
                $"Invoice '{invoice.InvoiceId}' total {invoice.Total} does not equal subtotal + tax ({computedTotal})",
                "Invoice",
                invoice.InvoiceId));
        }
    }

    private static void ValidatePayments(Canon canon, List<ValidationViolation> violations)
    {
        var invoiceIds = canon.Invoices.Select(i => i.InvoiceId).ToHashSet(StringComparer.Ordinal);
        var billIds = canon.Bills.Select(b => b.BillId).ToHashSet(StringComparer.Ordinal);
        var invoicesById = canon.Invoices.ToDictionary(i => i.InvoiceId);
        var billsById = canon.Bills.ToDictionary(b => b.BillId);
        var seenPaymentIds = new HashSet<string>(StringComparer.Ordinal);
        var paymentsByInvoice = new Dictionary<string, decimal>(StringComparer.Ordinal);
        var paymentsByBill = new Dictionary<string, decimal>(StringComparer.Ordinal);
        var hasPartialPayment = false;

        foreach (var payment in canon.Payments)
        {
            if (!seenPaymentIds.Add(payment.PaymentId))
            {
                violations.Add(new ValidationViolation(
                    "VR-081",
                    $"Duplicate payment id '{payment.PaymentId}'",
                    "Payment",
                    payment.PaymentId));
            }

            if (!AllowedPaymentMethods.Contains(payment.Method))
            {
                violations.Add(new ValidationViolation(
                    "VR-081",
                    $"Payment '{payment.PaymentId}' method '{payment.Method}' is not allowed",
                    "Payment",
                    payment.PaymentId));
            }

            var hasInvoice = !string.IsNullOrWhiteSpace(payment.InvoiceId);
            var hasBill = !string.IsNullOrWhiteSpace(payment.BillId);

            if (hasInvoice == hasBill)
            {
                violations.Add(new ValidationViolation(
                    "VR-081",
                    $"Payment '{payment.PaymentId}' must target exactly one invoiceId or billId",
                    "Payment",
                    payment.PaymentId));
            }

            if (hasInvoice)
            {
                if (!invoiceIds.Contains(payment.InvoiceId!))
                {
                    violations.Add(new ValidationViolation(
                        "VR-081",
                        $"Payment '{payment.PaymentId}' references unknown invoice '{payment.InvoiceId}'",
                        "Payment",
                        payment.PaymentId));
                }
                else
                {
                    paymentsByInvoice.TryGetValue(payment.InvoiceId!, out var running);
                    paymentsByInvoice[payment.InvoiceId!] = running + payment.Amount;
                }
            }
            else if (!billIds.Contains(payment.BillId!))
            {
                violations.Add(new ValidationViolation(
                    "VR-081",
                    $"Payment '{payment.PaymentId}' references unknown bill '{payment.BillId}'",
                    "Payment",
                    payment.PaymentId));
            }
            else
            {
                paymentsByBill.TryGetValue(payment.BillId!, out var running);
                paymentsByBill[payment.BillId!] = running + payment.Amount;
            }
        }

        foreach (var (invoiceId, paidTotal) in paymentsByInvoice)
        {
            var invoice = invoicesById[invoiceId];
            if (paidTotal > invoice.Total)
            {
                violations.Add(new ValidationViolation(
                    "VR-081",
                    $"Payments on invoice '{invoiceId}' total {paidTotal} exceeds invoice total {invoice.Total}",
                    "Payment",
                    invoiceId));
            }

            if (paidTotal > 0 && paidTotal < invoice.Total)
            {
                hasPartialPayment = true;
            }
        }

        foreach (var (billId, paidTotal) in paymentsByBill)
        {
            var bill = billsById[billId];
            if (paidTotal > 0 && paidTotal < bill.Total)
            {
                hasPartialPayment = true;
            }
        }

        if (canon.Payments.Count < 8)
        {
            violations.Add(new ValidationViolation(
                "VR-081",
                $"Minimum 8 payments required, found {canon.Payments.Count}",
                "Payment",
                "payments"));
        }

        foreach (var (billId, paidTotal) in paymentsByBill)
        {
            var bill = billsById[billId];
            if (paidTotal > bill.Total)
            {
                violations.Add(new ValidationViolation(
                    "VR-081",
                    $"Payments on bill '{billId}' total {paidTotal} exceeds bill total {bill.Total}",
                    "Payment",
                    billId));
            }
        }

        if (!hasPartialPayment)
        {
            violations.Add(new ValidationViolation(
                "VR-081",
                "At least one invoice or bill must have a partial payment (sum of payments less than total)",
                "Payment",
                "payments"));
        }
    }

    private static void ValidateSalesOrders(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        var organisationsById = canon.Organisations.ToDictionary(o => o.Id);
        var dealsById = canon.Deals.ToDictionary(d => d.DealId);
        var projectsById = canon.Projects.ToDictionary(p => p.Id);
        var quotesById = canon.Quotes.ToDictionary(q => q.QuoteId);
        var productIds = canon.Products.Select(p => p.ProductId).ToHashSet(StringComparer.Ordinal);
        var taxRatesById = canon.TaxRates.ToDictionary(t => t.TaxRateId);

        var seenSalesOrderIds = new HashSet<string>(StringComparer.Ordinal);
        var seenOrderNumbers = new HashSet<string>(StringComparer.Ordinal);

        foreach (var salesOrder in canon.SalesOrders)
        {
            if (!seenSalesOrderIds.Add(salesOrder.SalesOrderId))
            {
                violations.Add(new ValidationViolation(
                    "VR-084",
                    $"Duplicate sales order id '{salesOrder.SalesOrderId}'",
                    "SalesOrder",
                    salesOrder.SalesOrderId));
            }

            if (!seenOrderNumbers.Add(salesOrder.OrderNumber))
            {
                violations.Add(new ValidationViolation(
                    "VR-084",
                    $"Duplicate sales order number '{salesOrder.OrderNumber}'",
                    "SalesOrder",
                    salesOrder.SalesOrderId));
            }

            if (!SalesOrderNumberPattern().IsMatch(salesOrder.OrderNumber))
            {
                violations.Add(new ValidationViolation(
                    "VR-084",
                    $"Sales order number '{salesOrder.OrderNumber}' must match SO-YYYY-nnnn",
                    "SalesOrder",
                    salesOrder.SalesOrderId));
            }

            if (!AllowedSalesOrderStatuses.Contains(salesOrder.Status))
            {
                violations.Add(new ValidationViolation(
                    "VR-089",
                    $"Sales order status '{salesOrder.Status}' is not allowed",
                    "SalesOrder",
                    salesOrder.SalesOrderId));
            }

            if (!string.Equals(salesOrder.Currency, "GBP", StringComparison.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-089",
                    $"Sales order currency '{salesOrder.Currency}' must be GBP",
                    "SalesOrder",
                    salesOrder.SalesOrderId));
            }

            if (salesOrder.Lines.Count < 1 || salesOrder.Lines.Count > 5)
            {
                violations.Add(new ValidationViolation(
                    "VR-089",
                    $"Sales order '{salesOrder.SalesOrderId}' must have between 1 and 5 lines, found {salesOrder.Lines.Count}",
                    "SalesOrder",
                    salesOrder.SalesOrderId));
            }

            if (!organisationIds.Contains(salesOrder.AccountId))
            {
                violations.Add(new ValidationViolation(
                    "VR-085",
                    $"Sales order '{salesOrder.SalesOrderId}' references unknown account '{salesOrder.AccountId}'",
                    "SalesOrder",
                    salesOrder.SalesOrderId));
            }
            else if (!organisationsById[salesOrder.AccountId].Roles.Contains("customer", StringComparer.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-085",
                    $"Sales order '{salesOrder.SalesOrderId}' account '{salesOrder.AccountId}' must include customer role",
                    "SalesOrder",
                    salesOrder.SalesOrderId));
            }

            ValidateQuoteMainContact(
                salesOrder.ContactId,
                salesOrder.AccountId,
                organisationsById,
                personaIds,
                salesOrder.SalesOrderId,
                violations,
                contactRule: "VR-086",
                entityType: "SalesOrder");

            if (!string.IsNullOrWhiteSpace(salesOrder.DealId))
            {
                if (!dealsById.TryGetValue(salesOrder.DealId, out var deal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-087",
                        $"Sales order '{salesOrder.SalesOrderId}' references unknown deal '{salesOrder.DealId}'",
                        "SalesOrder",
                        salesOrder.SalesOrderId));
                }
                else if (!string.Equals(deal.AccountId, salesOrder.AccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-087",
                        $"Sales order '{salesOrder.SalesOrderId}' deal '{salesOrder.DealId}' belongs to a different account",
                        "SalesOrder",
                        salesOrder.SalesOrderId));
                }
            }

            if (!string.IsNullOrWhiteSpace(salesOrder.ProjectId))
            {
                if (!projectsById.TryGetValue(salesOrder.ProjectId, out var headerProject))
                {
                    violations.Add(new ValidationViolation(
                        "VR-087",
                        $"Sales order '{salesOrder.SalesOrderId}' references unknown project '{salesOrder.ProjectId}'",
                        "SalesOrder",
                        salesOrder.SalesOrderId));
                }
                else if (!string.Equals(headerProject.OrganisationId, salesOrder.AccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-087",
                        $"Sales order '{salesOrder.SalesOrderId}' project '{salesOrder.ProjectId}' is not sponsored by account '{salesOrder.AccountId}'",
                        "SalesOrder",
                        salesOrder.SalesOrderId));
                }
            }

            if (!string.IsNullOrWhiteSpace(salesOrder.RequestedDeliveryDate)
                && (!TryCompareDates(salesOrder.OrderDate, salesOrder.RequestedDeliveryDate, out var deliveryOrder)
                    || deliveryOrder > 0))
            {
                violations.Add(new ValidationViolation(
                    "VR-088",
                    $"Sales order '{salesOrder.SalesOrderId}' requestedDeliveryDate must be on or after orderDate",
                    "SalesOrder",
                    salesOrder.SalesOrderId));
            }

            ValidateSalesOrderMoney(
                salesOrder,
                taxRatesById,
                productIds,
                projectsById,
                quotesById,
                violations);
        }

        if (canon.SalesOrders.Count < 6)
        {
            violations.Add(new ValidationViolation(
                "VR-084",
                $"Minimum 6 sales orders required, found {canon.SalesOrders.Count}",
                "SalesOrder",
                "salesOrders"));
        }
    }

    private static void ValidateSalesOrderMoney(
        SalesOrder salesOrder,
        Dictionary<string, TaxRate> taxRatesById,
        HashSet<string> productIds,
        Dictionary<string, Project> projectsById,
        Dictionary<string, Quote> quotesById,
        List<ValidationViolation> violations)
    {
        decimal computedTaxTotal = 0;

        foreach (var line in salesOrder.Lines)
        {
            var expectedLineTotal = line.Quantity * line.UnitPrice;
            if (line.LineTotal != expectedLineTotal)
            {
                violations.Add(new ValidationViolation(
                    "VR-088",
                    $"Sales order '{salesOrder.SalesOrderId}' line total {line.LineTotal} does not equal quantity × unitPrice ({expectedLineTotal})",
                    "SalesOrder",
                    salesOrder.SalesOrderId));
            }

            if (!taxRatesById.TryGetValue(line.TaxRateId, out var taxRate))
            {
                violations.Add(new ValidationViolation(
                    "VR-087",
                    $"Sales order '{salesOrder.SalesOrderId}' line references unknown tax rate '{line.TaxRateId}'",
                    "SalesOrder",
                    salesOrder.SalesOrderId));
            }
            else
            {
                computedTaxTotal += RoundQuoteLineTax(line.LineTotal, taxRate.Percentage);
            }

            if (!string.IsNullOrWhiteSpace(line.ProductId) && !productIds.Contains(line.ProductId))
            {
                violations.Add(new ValidationViolation(
                    "VR-087",
                    $"Sales order '{salesOrder.SalesOrderId}' line references unknown product '{line.ProductId}'",
                    "SalesOrder",
                    salesOrder.SalesOrderId));
            }

            if (!string.IsNullOrWhiteSpace(line.ProjectId))
            {
                if (!projectsById.TryGetValue(line.ProjectId, out var project))
                {
                    violations.Add(new ValidationViolation(
                        "VR-087",
                        $"Sales order '{salesOrder.SalesOrderId}' line references unknown project '{line.ProjectId}'",
                        "SalesOrder",
                        salesOrder.SalesOrderId));
                }
                else if (!string.Equals(project.OrganisationId, salesOrder.AccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-087",
                        $"Sales order '{salesOrder.SalesOrderId}' line project '{line.ProjectId}' is not sponsored by account '{salesOrder.AccountId}'",
                        "SalesOrder",
                        salesOrder.SalesOrderId));
                }
            }

            if (!string.IsNullOrWhiteSpace(line.QuoteId))
            {
                if (!quotesById.TryGetValue(line.QuoteId, out var quote))
                {
                    violations.Add(new ValidationViolation(
                        "VR-087",
                        $"Sales order '{salesOrder.SalesOrderId}' line references unknown quote '{line.QuoteId}'",
                        "SalesOrder",
                        salesOrder.SalesOrderId));
                }
                else if (!string.Equals(quote.AccountId, salesOrder.AccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-087",
                        $"Sales order '{salesOrder.SalesOrderId}' line quote '{line.QuoteId}' belongs to a different account",
                        "SalesOrder",
                        salesOrder.SalesOrderId));
                }
            }
        }

        var computedSubtotal = salesOrder.Lines.Sum(l => l.LineTotal);
        var computedTotal = computedSubtotal + computedTaxTotal;

        if (salesOrder.Subtotal != computedSubtotal)
        {
            violations.Add(new ValidationViolation(
                "VR-088",
                $"Sales order '{salesOrder.SalesOrderId}' subtotal {salesOrder.Subtotal} does not equal sum of line totals ({computedSubtotal})",
                "SalesOrder",
                salesOrder.SalesOrderId));
        }

        if (salesOrder.TaxTotal != computedTaxTotal)
        {
            violations.Add(new ValidationViolation(
                "VR-088",
                $"Sales order '{salesOrder.SalesOrderId}' taxTotal {salesOrder.TaxTotal} does not equal computed tax ({computedTaxTotal})",
                "SalesOrder",
                salesOrder.SalesOrderId));
        }

        if (salesOrder.Total != computedTotal)
        {
            violations.Add(new ValidationViolation(
                "VR-088",
                $"Sales order '{salesOrder.SalesOrderId}' total {salesOrder.Total} does not equal subtotal + tax ({computedTotal})",
                "SalesOrder",
                salesOrder.SalesOrderId));
        }
    }

    private static void ValidateBills(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        var organisationsById = canon.Organisations.ToDictionary(o => o.Id);
        var dealsById = canon.Deals.ToDictionary(d => d.DealId);
        var casesById = canon.Cases.ToDictionary(c => c.CaseId);
        var projectsById = canon.Projects.ToDictionary(p => p.Id);
        var productIds = canon.Products.Select(p => p.ProductId).ToHashSet(StringComparer.Ordinal);
        var taxRatesById = canon.TaxRates.ToDictionary(t => t.TaxRateId);
        var paymentsByBill = canon.Payments
            .Where(p => !string.IsNullOrWhiteSpace(p.BillId))
            .GroupBy(p => p.BillId!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var seenBillIds = new HashSet<string>(StringComparer.Ordinal);
        var seenBillNumbers = new HashSet<string>(StringComparer.Ordinal);
        var hasOverdue = false;
        var hasCase011 = false;
        var hasHirePurchase = false;

        foreach (var bill in canon.Bills)
        {
            if (!seenBillIds.Add(bill.BillId))
            {
                violations.Add(new ValidationViolation(
                    "VR-090",
                    $"Duplicate bill id '{bill.BillId}'",
                    "Bill",
                    bill.BillId));
            }

            if (!seenBillNumbers.Add(bill.BillNumber))
            {
                violations.Add(new ValidationViolation(
                    "VR-090",
                    $"Duplicate bill number '{bill.BillNumber}'",
                    "Bill",
                    bill.BillId));
            }

            if (!BillNumberPattern().IsMatch(bill.BillNumber))
            {
                violations.Add(new ValidationViolation(
                    "VR-090",
                    $"Bill number '{bill.BillNumber}' must match BILL-YYYY-nnnn",
                    "Bill",
                    bill.BillId));
            }

            if (!AllowedBillStatuses.Contains(bill.Status))
            {
                violations.Add(new ValidationViolation(
                    "VR-095",
                    $"Bill status '{bill.Status}' is not allowed",
                    "Bill",
                    bill.BillId));
            }

            if (!string.Equals(bill.Currency, "GBP", StringComparison.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-095",
                    $"Bill currency '{bill.Currency}' must be GBP",
                    "Bill",
                    bill.BillId));
            }

            if (bill.Lines.Count < 2 || bill.Lines.Count > 5)
            {
                violations.Add(new ValidationViolation(
                    "VR-095",
                    $"Bill '{bill.BillId}' must have between 2 and 5 lines, found {bill.Lines.Count}",
                    "Bill",
                    bill.BillId));
            }

            if (!organisationIds.Contains(bill.SupplierAccountId))
            {
                violations.Add(new ValidationViolation(
                    "VR-091",
                    $"Bill '{bill.BillId}' references unknown supplier '{bill.SupplierAccountId}'",
                    "Bill",
                    bill.BillId));
            }
            else if (!organisationsById[bill.SupplierAccountId].Roles.Contains("supplier", StringComparer.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-091",
                    $"Bill '{bill.BillId}' supplier '{bill.SupplierAccountId}' must include supplier role",
                    "Bill",
                    bill.BillId));
            }

            ValidateQuoteMainContact(
                bill.ContactId,
                bill.SupplierAccountId,
                organisationsById,
                personaIds,
                bill.BillId,
                violations,
                contactRule: "VR-092",
                entityType: "Bill");

            if (!string.IsNullOrWhiteSpace(bill.DealId))
            {
                if (!dealsById.TryGetValue(bill.DealId, out var deal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-093",
                        $"Bill '{bill.BillId}' references unknown deal '{bill.DealId}'",
                        "Bill",
                        bill.BillId));
                }
                else if (!string.Equals(deal.AccountId, bill.SupplierAccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-093",
                        $"Bill '{bill.BillId}' deal '{bill.DealId}' belongs to a different supplier account",
                        "Bill",
                        bill.BillId));
                }
            }

            if (!string.IsNullOrWhiteSpace(bill.CaseId))
            {
                if (!casesById.ContainsKey(bill.CaseId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-093",
                        $"Bill '{bill.BillId}' references unknown case '{bill.CaseId}'",
                        "Bill",
                        bill.BillId));
                }

                if (string.Equals(bill.CaseId, "case-011", StringComparison.Ordinal))
                {
                    hasCase011 = true;
                }
            }

            if (!TryCompareDates(bill.IssueDate, bill.DueDate, out var dateOrder) || dateOrder > 0)
            {
                violations.Add(new ValidationViolation(
                    "VR-094",
                    $"Bill '{bill.BillId}' dueDate must be on or after issueDate",
                    "Bill",
                    bill.BillId));
            }

            paymentsByBill.TryGetValue(bill.BillId, out var paidAmount);
            var expectedAmountDue = Math.Max(0m, bill.Total - paidAmount);

            if (bill.AmountDue != expectedAmountDue)
            {
                violations.Add(new ValidationViolation(
                    "VR-094",
                    $"Bill '{bill.BillId}' amountDue {bill.AmountDue} does not equal total minus payments ({expectedAmountDue})",
                    "Bill",
                    bill.BillId));
            }

            if (string.Equals(bill.Status, "Paid", StringComparison.Ordinal)
                && (bill.AmountDue != 0 || paidAmount != bill.Total))
            {
                violations.Add(new ValidationViolation(
                    "VR-095",
                    $"Bill '{bill.BillId}' status Paid requires amountDue 0 and payments totalling the bill total",
                    "Bill",
                    bill.BillId));
            }
            else if (string.Equals(bill.Status, "Overdue", StringComparison.Ordinal)
                     && bill.AmountDue <= 0)
            {
                violations.Add(new ValidationViolation(
                    "VR-095",
                    $"Bill '{bill.BillId}' status Overdue requires amountDue greater than 0",
                    "Bill",
                    bill.BillId));
            }
            else if (string.Equals(bill.Status, "Draft", StringComparison.Ordinal)
                     && paidAmount > 0)
            {
                violations.Add(new ValidationViolation(
                    "VR-095",
                    $"Bill '{bill.BillId}' status Draft must not have payments",
                    "Bill",
                    bill.BillId));
            }

            if (string.Equals(bill.Status, "Overdue", StringComparison.Ordinal))
            {
                hasOverdue = true;
            }

            if (bill.IsPaidByHirePurchase == true)
            {
                hasHirePurchase = true;
                if (string.Equals(bill.Status, "Draft", StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-114",
                        $"Bill '{bill.BillId}' cannot set isPaidByHirePurchase when status is Draft",
                        "Bill",
                        bill.BillId));
                }
            }

            ValidateBillMoney(bill, taxRatesById, productIds, projectsById, violations);
        }

        if (canon.Bills.Count < 6)
        {
            violations.Add(new ValidationViolation(
                "VR-090",
                $"Minimum 6 bills required, found {canon.Bills.Count}",
                "Bill",
                "bills"));
        }

        if (!hasCase011)
        {
            violations.Add(new ValidationViolation(
                "VR-093",
                "At least one bill must reference case-011",
                "Bill",
                "bills"));
        }

        if (!hasOverdue)
        {
            violations.Add(new ValidationViolation(
                "VR-095",
                "At least one bill must have status Overdue",
                "Bill",
                "bills"));
        }

        if (!hasHirePurchase)
        {
            violations.Add(new ValidationViolation(
                "VR-114",
                "At least one bill must set isPaidByHirePurchase",
                "Bill",
                "bills"));
        }
    }

    private static void ValidateBillMoney(
        Bill bill,
        Dictionary<string, TaxRate> taxRatesById,
        HashSet<string> productIds,
        Dictionary<string, Project> projectsById,
        List<ValidationViolation> violations)
    {
        decimal computedTaxTotal = 0;

        foreach (var line in bill.Lines)
        {
            var expectedLineTotal = line.Quantity * line.UnitPrice;
            if (line.LineTotal != expectedLineTotal)
            {
                violations.Add(new ValidationViolation(
                    "VR-094",
                    $"Bill '{bill.BillId}' line total {line.LineTotal} does not equal quantity × unitPrice ({expectedLineTotal})",
                    "Bill",
                    bill.BillId));
            }

            if (!taxRatesById.TryGetValue(line.TaxRateId, out var taxRate))
            {
                violations.Add(new ValidationViolation(
                    "VR-093",
                    $"Bill '{bill.BillId}' line references unknown tax rate '{line.TaxRateId}'",
                    "Bill",
                    bill.BillId));
            }
            else
            {
                computedTaxTotal += RoundQuoteLineTax(line.LineTotal, taxRate.Percentage);
            }

            if (!string.IsNullOrWhiteSpace(line.ProductId) && !productIds.Contains(line.ProductId))
            {
                violations.Add(new ValidationViolation(
                    "VR-093",
                    $"Bill '{bill.BillId}' line references unknown product '{line.ProductId}'",
                    "Bill",
                    bill.BillId));
            }

            if (!string.IsNullOrWhiteSpace(line.ProjectId) && !projectsById.ContainsKey(line.ProjectId))
            {
                violations.Add(new ValidationViolation(
                    "VR-093",
                    $"Bill '{bill.BillId}' line references unknown project '{line.ProjectId}'",
                    "Bill",
                    bill.BillId));
            }

            ValidateBillLineRebillFields(bill.BillId, line, projectsById, violations);
        }

        var computedSubtotal = bill.Lines.Sum(l => l.LineTotal);
        var computedTotal = computedSubtotal + computedTaxTotal;

        if (bill.Subtotal != computedSubtotal)
        {
            violations.Add(new ValidationViolation(
                "VR-094",
                $"Bill '{bill.BillId}' subtotal {bill.Subtotal} does not equal sum of line totals ({computedSubtotal})",
                "Bill",
                bill.BillId));
        }

        if (bill.TaxTotal != computedTaxTotal)
        {
            violations.Add(new ValidationViolation(
                "VR-094",
                $"Bill '{bill.BillId}' taxTotal {bill.TaxTotal} does not equal computed tax ({computedTaxTotal})",
                "Bill",
                bill.BillId));
        }

        if (bill.Total != computedTotal)
        {
            violations.Add(new ValidationViolation(
                "VR-094",
                $"Bill '{bill.BillId}' total {bill.Total} does not equal subtotal + tax ({computedTotal})",
                "Bill",
                bill.BillId));
        }
    }

    private static void ValidateCreditNotes(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        var organisationsById = canon.Organisations.ToDictionary(o => o.Id);
        var invoicesById = canon.Invoices.ToDictionary(i => i.InvoiceId);
        var projectsById = canon.Projects.ToDictionary(p => p.Id);
        var productIds = canon.Products.Select(p => p.ProductId).ToHashSet(StringComparer.Ordinal);
        var taxRatesById = canon.TaxRates.ToDictionary(t => t.TaxRateId);

        var seenCreditNoteIds = new HashSet<string>(StringComparer.Ordinal);
        var seenCreditNoteNumbers = new HashSet<string>(StringComparer.Ordinal);

        foreach (var creditNote in canon.CreditNotes)
        {
            if (!seenCreditNoteIds.Add(creditNote.CreditNoteId))
            {
                violations.Add(new ValidationViolation(
                    "VR-082",
                    $"Duplicate credit note id '{creditNote.CreditNoteId}'",
                    "CreditNote",
                    creditNote.CreditNoteId));
            }

            if (!seenCreditNoteNumbers.Add(creditNote.CreditNoteNumber))
            {
                violations.Add(new ValidationViolation(
                    "VR-082",
                    $"Duplicate credit note number '{creditNote.CreditNoteNumber}'",
                    "CreditNote",
                    creditNote.CreditNoteId));
            }

            if (!CreditNoteNumberPattern().IsMatch(creditNote.CreditNoteNumber))
            {
                violations.Add(new ValidationViolation(
                    "VR-082",
                    $"Credit note number '{creditNote.CreditNoteNumber}' must match CRN-YYYY-nnnn",
                    "CreditNote",
                    creditNote.CreditNoteId));
            }

            if (!string.Equals(creditNote.Currency, "GBP", StringComparison.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-083",
                    $"Credit note currency '{creditNote.Currency}' must be GBP",
                    "CreditNote",
                    creditNote.CreditNoteId));
            }

            if (creditNote.Lines.Count < 2 || creditNote.Lines.Count > 5)
            {
                violations.Add(new ValidationViolation(
                    "VR-083",
                    $"Credit note '{creditNote.CreditNoteId}' must have between 2 and 5 lines, found {creditNote.Lines.Count}",
                    "CreditNote",
                    creditNote.CreditNoteId));
            }

            if (!organisationIds.Contains(creditNote.AccountId))
            {
                violations.Add(new ValidationViolation(
                    "VR-082",
                    $"Credit note '{creditNote.CreditNoteId}' references unknown account '{creditNote.AccountId}'",
                    "CreditNote",
                    creditNote.CreditNoteId));
            }
            else if (!organisationsById[creditNote.AccountId].Roles.Contains("customer", StringComparer.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-082",
                    $"Credit note '{creditNote.CreditNoteId}' account '{creditNote.AccountId}' must include customer role",
                    "CreditNote",
                    creditNote.CreditNoteId));
            }

            ValidateQuoteMainContact(
                creditNote.ContactId,
                creditNote.AccountId,
                organisationsById,
                personaIds,
                creditNote.CreditNoteId,
                violations,
                contactRule: "VR-082",
                entityType: "CreditNote");

            if (!string.IsNullOrWhiteSpace(creditNote.InvoiceId))
            {
                if (!invoicesById.TryGetValue(creditNote.InvoiceId, out var invoice))
                {
                    violations.Add(new ValidationViolation(
                        "VR-082",
                        $"Credit note '{creditNote.CreditNoteId}' references unknown invoice '{creditNote.InvoiceId}'",
                        "CreditNote",
                        creditNote.CreditNoteId));
                }
                else if (!string.Equals(invoice.AccountId, creditNote.AccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-082",
                        $"Credit note '{creditNote.CreditNoteId}' invoice '{creditNote.InvoiceId}' belongs to a different account",
                        "CreditNote",
                        creditNote.CreditNoteId));
                }
            }

            ValidateCreditNoteMoney(creditNote, taxRatesById, productIds, projectsById, violations);
        }

        if (canon.CreditNotes.Count < 3)
        {
            violations.Add(new ValidationViolation(
                "VR-082",
                $"Minimum 3 credit notes required, found {canon.CreditNotes.Count}",
                "CreditNote",
                "creditNotes"));
        }
    }

    private static void ValidateCreditNoteMoney(
        CreditNote creditNote,
        Dictionary<string, TaxRate> taxRatesById,
        HashSet<string> productIds,
        Dictionary<string, Project> projectsById,
        List<ValidationViolation> violations)
    {
        decimal computedTaxTotal = 0;

        foreach (var line in creditNote.Lines)
        {
            var expectedLineTotal = line.Quantity * line.UnitPrice;
            if (line.LineTotal != expectedLineTotal)
            {
                violations.Add(new ValidationViolation(
                    "VR-083",
                    $"Credit note '{creditNote.CreditNoteId}' line total {line.LineTotal} does not equal quantity × unitPrice ({expectedLineTotal})",
                    "CreditNote",
                    creditNote.CreditNoteId));
            }

            if (!taxRatesById.TryGetValue(line.TaxRateId, out var taxRate))
            {
                violations.Add(new ValidationViolation(
                    "VR-083",
                    $"Credit note '{creditNote.CreditNoteId}' line references unknown tax rate '{line.TaxRateId}'",
                    "CreditNote",
                    creditNote.CreditNoteId));
            }
            else
            {
                computedTaxTotal += RoundQuoteLineTax(line.LineTotal, taxRate.Percentage);
            }

            if (!string.IsNullOrWhiteSpace(line.ProductId) && !productIds.Contains(line.ProductId))
            {
                violations.Add(new ValidationViolation(
                    "VR-083",
                    $"Credit note '{creditNote.CreditNoteId}' line references unknown product '{line.ProductId}'",
                    "CreditNote",
                    creditNote.CreditNoteId));
            }

            if (!string.IsNullOrWhiteSpace(line.ProjectId))
            {
                if (!projectsById.TryGetValue(line.ProjectId, out var project))
                {
                    violations.Add(new ValidationViolation(
                        "VR-083",
                        $"Credit note '{creditNote.CreditNoteId}' line references unknown project '{line.ProjectId}'",
                        "CreditNote",
                        creditNote.CreditNoteId));
                }
                else if (!string.Equals(project.OrganisationId, creditNote.AccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-083",
                        $"Credit note '{creditNote.CreditNoteId}' line project '{line.ProjectId}' is not sponsored by account '{creditNote.AccountId}'",
                        "CreditNote",
                        creditNote.CreditNoteId));
                }
            }
        }

        var computedSubtotal = creditNote.Lines.Sum(l => l.LineTotal);
        var computedTotal = computedSubtotal + computedTaxTotal;

        if (creditNote.Subtotal != computedSubtotal)
        {
            violations.Add(new ValidationViolation(
                "VR-083",
                $"Credit note '{creditNote.CreditNoteId}' subtotal {creditNote.Subtotal} does not equal sum of line totals ({computedSubtotal})",
                "CreditNote",
                creditNote.CreditNoteId));
        }

        if (creditNote.TaxTotal != computedTaxTotal)
        {
            violations.Add(new ValidationViolation(
                "VR-083",
                $"Credit note '{creditNote.CreditNoteId}' taxTotal {creditNote.TaxTotal} does not equal computed tax ({computedTaxTotal})",
                "CreditNote",
                creditNote.CreditNoteId));
        }

        if (creditNote.Total != computedTotal)
        {
            violations.Add(new ValidationViolation(
                "VR-083",
                $"Credit note '{creditNote.CreditNoteId}' total {creditNote.Total} does not equal subtotal + tax ({computedTotal})",
                "CreditNote",
                creditNote.CreditNoteId));
        }
    }

    private static bool TryCompareDates(string left, string right, out int comparison)
    {
        comparison = 0;
        if (!TryParseCanonDate(left, out var leftDate) || !TryParseCanonDate(right, out var rightDate))
        {
            return false;
        }

        comparison = leftDate.CompareTo(rightDate);
        return true;
    }

    private static bool TryParseCanonDate(string value, out DateOnly date)
    {
        if (DateOnly.TryParse(value, out date))
        {
            return true;
        }

        if (value.Length == 7 && DateOnly.TryParse($"{value}-01", out date))
        {
            return true;
        }

        date = default;
        return false;
    }

    private static void ValidateLeads(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var lead in canon.Leads)
        {
            if (!seenIds.Add(lead.LeadId))
            {
                violations.Add(new ValidationViolation(
                    "VR-065",
                    $"Duplicate lead id '{lead.LeadId}'",
                    "Lead",
                    lead.LeadId));
            }

            if (!AllowedLeadStatuses.Contains(lead.Status))
            {
                violations.Add(new ValidationViolation(
                    "VR-065",
                    $"Lead status '{lead.Status}' is not allowed",
                    "Lead",
                    lead.LeadId));
            }

            if (!AllowedLeadSources.Contains(lead.Source))
            {
                violations.Add(new ValidationViolation(
                    "VR-065",
                    $"Lead source '{lead.Source}' is not allowed",
                    "Lead",
                    lead.LeadId));
            }

            if (lead.Rating is not null && !AllowedLeadRatings.Contains(lead.Rating))
            {
                violations.Add(new ValidationViolation(
                    "VR-065",
                    $"Lead rating '{lead.Rating}' is not allowed",
                    "Lead",
                    lead.LeadId));
            }

            var isConverted = string.Equals(lead.Status, "Converted", StringComparison.Ordinal);
            if (isConverted)
            {
                if (string.IsNullOrWhiteSpace(lead.ConvertedContactId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-066",
                        "Converted leads must include convertedContactId",
                        "Lead",
                        lead.LeadId));
                }
                else if (!personaIds.Contains(lead.ConvertedContactId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-066",
                        $"convertedContactId '{lead.ConvertedContactId}' does not reference an existing persona",
                        "Lead",
                        lead.LeadId));
                }
            }
            else if (!string.IsNullOrWhiteSpace(lead.ConvertedContactId))
            {
                violations.Add(new ValidationViolation(
                    "VR-066",
                    "convertedContactId must be omitted unless status is Converted",
                    "Lead",
                    lead.LeadId));
            }

            if (!string.IsNullOrWhiteSpace(lead.AccountId) && !organisationIds.Contains(lead.AccountId))
            {
                violations.Add(new ValidationViolation(
                    "VR-067",
                    $"accountId '{lead.AccountId}' does not reference an existing organisation",
                    "Lead",
                    lead.LeadId));
            }
        }

        if (canon.Leads.Count < 10)
        {
            violations.Add(new ValidationViolation(
                "VR-065",
                $"Minimum 10 leads required, found {canon.Leads.Count}",
                "Lead",
                "leads"));
        }
    }

    private static void ValidateActivities(
        Canon canon,
        HashSet<string> personaIds,
        List<ValidationViolation> violations)
    {
        var dealIds = canon.Deals.Select(d => d.DealId).ToHashSet(StringComparer.Ordinal);
        var caseIds = canon.Cases.Select(c => c.CaseId).ToHashSet(StringComparer.Ordinal);
        var leadIds = canon.Leads.Select(l => l.LeadId).ToHashSet(StringComparer.Ordinal);
        var invoiceIds = canon.Invoices.Select(i => i.InvoiceId).ToHashSet(StringComparer.Ordinal);
        var billIds = canon.Bills.Select(b => b.BillId).ToHashSet(StringComparer.Ordinal);
        var quoteIds = canon.Quotes.Select(q => q.QuoteId).ToHashSet(StringComparer.Ordinal);
        var salesOrderIds = canon.SalesOrders.Select(s => s.SalesOrderId).ToHashSet(StringComparer.Ordinal);

        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        var hasAliasStory = false;
        var hasBlackBessStory = false;
        var hasCase011 = false;
        var hasBill003 = false;

        foreach (var activity in canon.Activities)
        {
            if (!seenIds.Add(activity.ActivityId))
            {
                violations.Add(new ValidationViolation(
                    "VR-096",
                    $"Duplicate activity id '{activity.ActivityId}'",
                    "Activity",
                    activity.ActivityId));
            }

            if (!AllowedActivityTypes.Contains(activity.Type))
            {
                violations.Add(new ValidationViolation(
                    "VR-096",
                    $"Activity type '{activity.Type}' is not allowed",
                    "Activity",
                    activity.ActivityId));
            }

            if (!AllowedActivityStatuses.Contains(activity.Status))
            {
                violations.Add(new ValidationViolation(
                    "VR-096",
                    $"Activity status '{activity.Status}' is not allowed",
                    "Activity",
                    activity.ActivityId));
            }

            if (!AllowedRegardingTypes.Contains(activity.RegardingType))
            {
                violations.Add(new ValidationViolation(
                    "VR-096",
                    $"Activity regardingType '{activity.RegardingType}' is not allowed",
                    "Activity",
                    activity.ActivityId));
            }

            if (!personaIds.Contains(activity.OwnerContactId))
            {
                violations.Add(new ValidationViolation(
                    "VR-097",
                    $"Activity '{activity.ActivityId}' references unknown owner '{activity.OwnerContactId}'",
                    "Activity",
                    activity.ActivityId));
            }

            if (activity.Subject.Length > MaxActivitySubjectLength)
            {
                violations.Add(new ValidationViolation(
                    "VR-097",
                    $"Activity '{activity.ActivityId}' subject exceeds {MaxActivitySubjectLength} characters",
                    "Activity",
                    activity.ActivityId));
            }

            if (activity.Description.Length > MaxActivityDescriptionLength)
            {
                violations.Add(new ValidationViolation(
                    "VR-097",
                    $"Activity '{activity.ActivityId}' description exceeds {MaxActivityDescriptionLength} characters",
                    "Activity",
                    activity.ActivityId));
            }

            if (string.Equals(activity.Type, "Task", StringComparison.Ordinal)
                && string.Equals(activity.Status, "Open", StringComparison.Ordinal)
                && string.IsNullOrWhiteSpace(activity.DueDate))
            {
                violations.Add(new ValidationViolation(
                    "VR-097",
                    $"Open task '{activity.ActivityId}' requires dueDate",
                    "Activity",
                    activity.ActivityId));
            }

            if (!string.IsNullOrWhiteSpace(activity.DueDate)
                && (!TryCompareDates(activity.ActivityDate, activity.DueDate, out var dueOrder) || dueOrder > 0))
            {
                violations.Add(new ValidationViolation(
                    "VR-097",
                    $"Activity '{activity.ActivityId}' dueDate must be on or after activityDate",
                    "Activity",
                    activity.ActivityId));
            }

            if (activity.DurationMinutes is not null)
            {
                if (!DurationAllowedActivityTypes.Contains(activity.Type))
                {
                    violations.Add(new ValidationViolation(
                        "VR-097",
                        $"Activity '{activity.ActivityId}' durationMinutes is only allowed for Call or Meeting",
                        "Activity",
                        activity.ActivityId));
                }
                else if (activity.DurationMinutes <= 0)
                {
                    violations.Add(new ValidationViolation(
                        "VR-097",
                        $"Activity '{activity.ActivityId}' durationMinutes must be positive",
                        "Activity",
                        activity.ActivityId));
                }
                else if (activity.DurationMinutes > MaxActivityDurationMinutes)
                {
                    violations.Add(new ValidationViolation(
                        "VR-097",
                        $"Activity '{activity.ActivityId}' durationMinutes must be at most {MaxActivityDurationMinutes}",
                        "Activity",
                        activity.ActivityId));
                }
            }

            if (!RegardingExists(
                    activity,
                    personaIds,
                    dealIds,
                    caseIds,
                    leadIds,
                    invoiceIds,
                    billIds,
                    quoteIds,
                    salesOrderIds))
            {
                violations.Add(new ValidationViolation(
                    "VR-098",
                    $"Activity '{activity.ActivityId}' regardingId '{activity.RegardingId}' does not resolve for regardingType '{activity.RegardingType}'",
                    "Activity",
                    activity.ActivityId));
            }

            if (activity.RegardingType == "case" && activity.RegardingId == "case-001"
                || activity.RegardingType == "deal" && activity.RegardingId == "deal-004")
            {
                hasAliasStory = true;
            }

            if (activity.RegardingType == "deal"
                && (activity.RegardingId == "deal-007"
                    || activity.RegardingId == "deal-015"
                    || activity.RegardingId == "deal-022"))
            {
                hasBlackBessStory = true;
            }

            if (activity.RegardingType == "case" && activity.RegardingId == "case-011")
            {
                hasCase011 = true;
            }

            if (activity.RegardingType == "bill" && activity.RegardingId == "bill-003")
            {
                hasBill003 = true;
            }
        }

        if (canon.Activities.Count < 20 || canon.Activities.Count > 25)
        {
            violations.Add(new ValidationViolation(
                "VR-096",
                $"Activities count must be between 20 and 25, found {canon.Activities.Count}",
                "Activity",
                "activities"));
        }

        if (!hasAliasStory)
        {
            violations.Add(new ValidationViolation(
                "VR-099",
                "At least one activity must reference case-001 or deal-004 (alias mix-up story)",
                "Activity",
                "activities"));
        }

        if (!hasBlackBessStory)
        {
            violations.Add(new ValidationViolation(
                "VR-099",
                "At least one activity must reference deal-007, deal-015, or deal-022 (Black Bess story)",
                "Activity",
                "activities"));
        }

        if (!hasCase011)
        {
            violations.Add(new ValidationViolation(
                "VR-099",
                "At least one activity must reference case-011 (AP dispute story)",
                "Activity",
                "activities"));
        }

        if (!hasBill003)
        {
            violations.Add(new ValidationViolation(
                "VR-099",
                "At least one activity must reference bill-003 (AP dispute bill)",
                "Activity",
                "activities"));
        }
    }

    private static bool RegardingExists(
        Activity activity,
        HashSet<string> personaIds,
        HashSet<string> dealIds,
        HashSet<string> caseIds,
        HashSet<string> leadIds,
        HashSet<string> invoiceIds,
        HashSet<string> billIds,
        HashSet<string> quoteIds,
        HashSet<string> salesOrderIds) =>
        activity.RegardingType switch
        {
            "contact" => personaIds.Contains(activity.RegardingId),
            "deal" => dealIds.Contains(activity.RegardingId),
            "case" => caseIds.Contains(activity.RegardingId),
            "lead" => leadIds.Contains(activity.RegardingId),
            "invoice" => invoiceIds.Contains(activity.RegardingId),
            "bill" => billIds.Contains(activity.RegardingId),
            "quote" => quoteIds.Contains(activity.RegardingId),
            "salesOrder" => salesOrderIds.Contains(activity.RegardingId),
            _ => false
        };

    private static void ValidateCareerPortfolio(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        ValidateExperiencePersonaLinks(canon, personaIds, organisationIds, violations);
        ValidateEducationPersonaLinks(canon, personaIds, organisationIds, violations);
        ValidateProjectLinks(canon, personaIds, organisationIds, violations);
        ValidateAchievementLinks(canon, personaIds, violations);
        ValidateExperienceGroupingUniqueness(canon, violations);
        ValidateCareerDateRanges(canon, violations);
        ValidatePrimaryCareerPortfolioVolumes(canon, violations);
        ValidateSharedCatalogMembership(canon, violations);
    }

    private static void ValidateExperiencePersonaLinks(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        foreach (var experience in canon.Experience)
        {
            if (!personaIds.Contains(experience.PersonaId))
            {
                violations.Add(new ValidationViolation(
                    "VR-020",
                    $"Experience '{experience.Id}' references unknown persona '{experience.PersonaId}'",
                    "Experience",
                    experience.Id));
            }

            if (!string.IsNullOrWhiteSpace(experience.OrganisationId)
                && !organisationIds.Contains(experience.OrganisationId))
            {
                violations.Add(new ValidationViolation(
                    "VR-021",
                    $"Experience '{experience.Id}' references unknown organisation '{experience.OrganisationId}'",
                    "Experience",
                    experience.Id));
            }
        }
    }

    private static void ValidateEducationPersonaLinks(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        foreach (var education in canon.Education)
        {
            if (!personaIds.Contains(education.PersonaId))
            {
                violations.Add(new ValidationViolation(
                    "VR-020",
                    $"Education '{education.Id}' references unknown persona '{education.PersonaId}'",
                    "Education",
                    education.Id));
            }

            if (!string.IsNullOrWhiteSpace(education.OrganisationId)
                && !organisationIds.Contains(education.OrganisationId))
            {
                violations.Add(new ValidationViolation(
                    "VR-021",
                    $"Education '{education.Id}' references unknown organisation '{education.OrganisationId}'",
                    "Education",
                    education.Id));
            }
        }
    }

    private static void ValidateProjectLinks(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        foreach (var project in canon.Projects)
        {
            foreach (var personaId in project.LinkedPersonaIds)
            {
                if (!personaIds.Contains(personaId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-020",
                        $"Project '{project.Id}' references unknown persona '{personaId}'",
                        "Project",
                        project.Id));
                }
            }

            if (string.IsNullOrWhiteSpace(project.OrganisationId))
            {
                violations.Add(new ValidationViolation(
                    "VR-023",
                    $"Project '{project.Id}' is missing organisation id",
                    "Project",
                    project.Id));
            }
            else if (!organisationIds.Contains(project.OrganisationId))
            {
                violations.Add(new ValidationViolation(
                    "VR-021",
                    $"Project '{project.Id}' references unknown organisation '{project.OrganisationId}'",
                    "Project",
                    project.Id));
            }
        }
    }

    private static void ValidateAchievementLinks(
        Canon canon,
        HashSet<string> personaIds,
        List<ValidationViolation> violations)
    {
        foreach (var achievement in canon.Achievements)
        {
            if (achievement.PersonaIds.Count == 0)
            {
                violations.Add(new ValidationViolation(
                    "VR-022",
                    $"Achievement '{achievement.Id}' has no persona memberships",
                    "Achievement",
                    achievement.Id));
            }

            foreach (var personaId in achievement.PersonaIds)
            {
                if (!personaIds.Contains(personaId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-020",
                        $"Achievement '{achievement.Id}' references unknown persona '{personaId}'",
                        "Achievement",
                        achievement.Id));
                }
            }
        }
    }

    private static void ValidateExperienceGroupingUniqueness(
        Canon canon,
        List<ValidationViolation> violations)
    {
        var keys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var experience in canon.Experience)
        {
            var orgKey = GetExperienceOrganisationKey(experience);
            var compositeKey = $"{experience.PersonaId}::{orgKey}";
            if (keys.TryGetValue(compositeKey, out var existingId))
            {
                violations.Add(new ValidationViolation(
                    "VR-025",
                    $"Persona '{experience.PersonaId}' has duplicate experience grouping for organisation '{orgKey}' ('{existingId}' and '{experience.Id}')",
                    "Experience",
                    experience.Id));
            }
            else
            {
                keys[compositeKey] = experience.Id;
            }
        }
    }

    private static string GetExperienceOrganisationKey(Experience experience) =>
        !string.IsNullOrWhiteSpace(experience.OrganisationId)
            ? experience.OrganisationId
            : experience.OrganisationName.Trim();

    private static void ValidateCareerDateRanges(Canon canon, List<ValidationViolation> violations)
    {
        foreach (var experience in canon.Experience)
        {
            foreach (var role in experience.Roles)
            {
                if (TryParseStructuredDate(role.Start, out var start)
                    && TryParseStructuredDate(role.End, out var end)
                    && end < start)
                {
                    violations.Add(new ValidationViolation(
                        "VR-026",
                        $"Role '{role.Title}' in experience '{experience.Id}' ends before it starts",
                        "Role",
                        experience.Id));
                }
            }
        }

        foreach (var education in canon.Education)
        {
            if (TryParseStructuredDate(education.Start, out var start)
                && TryParseStructuredDate(education.End, out var end)
                && end < start)
            {
                violations.Add(new ValidationViolation(
                    "VR-026",
                    $"Education '{education.Id}' ends before it starts",
                    "Education",
                    education.Id));
            }
        }
    }

    private static void ValidatePrimaryCareerPortfolioVolumes(
        Canon canon,
        List<ValidationViolation> violations)
    {
        const string primaryId = Career.CareerPortfolioPresenter.PrimaryPersonaId;

        var experienceGroupings = canon.Experience
            .Where(e => e.PersonaId == primaryId)
            .ToList();
        if (experienceGroupings.Count < 3)
        {
            violations.Add(new ValidationViolation(
                "VR-024",
                $"Primary persona '{primaryId}' requires at least 3 experience groupings, found {experienceGroupings.Count}",
                "Persona",
                primaryId));
        }

        var education = canon.Education.Where(e => e.PersonaId == primaryId).ToList();
        if (education.Count < 2)
        {
            violations.Add(new ValidationViolation(
                "VR-024",
                $"Primary persona '{primaryId}' requires at least 2 education entries, found {education.Count}",
                "Persona",
                primaryId));
        }

        var projects = canon.Projects.Where(p => p.LinkedPersonaIds.Contains(primaryId)).ToList();
        if (projects.Count < 3)
        {
            violations.Add(new ValidationViolation(
                "VR-024",
                $"Primary persona '{primaryId}' requires at least 3 linked projects, found {projects.Count}",
                "Persona",
                primaryId));
        }

        var achievements = canon.Achievements.Where(a => a.PersonaIds.Contains(primaryId)).ToList();
        if (achievements.Count < 4)
        {
            violations.Add(new ValidationViolation(
                "VR-024",
                $"Primary persona '{primaryId}' requires at least 4 linked achievements, found {achievements.Count}",
                "Persona",
                primaryId));
        }

        var hasRoleExtra = experienceGroupings
            .SelectMany(e => e.Roles)
            .Any(r => !string.IsNullOrWhiteSpace(r.ExtraInfo));
        if (!hasRoleExtra)
        {
            violations.Add(new ValidationViolation(
                "VR-024",
                $"Primary persona '{primaryId}' requires at least one role with extra info or tooltip text",
                "Persona",
                primaryId));
        }

        var hasRoleFeaturedLink = experienceGroupings
            .SelectMany(e => e.Roles)
            .Any(r => r.FeaturedLinks.Count > 0);
        if (!hasRoleFeaturedLink)
        {
            violations.Add(new ValidationViolation(
                "VR-024",
                $"Primary persona '{primaryId}' requires at least one role with featured links",
                "Persona",
                primaryId));
        }

        if (!education.Any(e => e.FeaturedLink is not null))
        {
            violations.Add(new ValidationViolation(
                "VR-024",
                $"Primary persona '{primaryId}' requires at least one education entry with a featured link",
                "Persona",
                primaryId));
        }

        if (!projects.Any(p => p.FeaturedCta is not null))
        {
            violations.Add(new ValidationViolation(
                "VR-024",
                $"Primary persona '{primaryId}' requires at least one project with a featured call-to-action",
                "Persona",
                primaryId));
        }

        if (!achievements.Any(a => !string.IsNullOrWhiteSpace(a.Url)))
        {
            violations.Add(new ValidationViolation(
                "VR-024",
                $"Primary persona '{primaryId}' requires at least one achievement with a URL",
                "Persona",
                primaryId));
        }

        if (!achievements.Any(a => string.IsNullOrWhiteSpace(a.Url)))
        {
            violations.Add(new ValidationViolation(
                "VR-024",
                $"Primary persona '{primaryId}' requires at least one achievement without a URL",
                "Persona",
                primaryId));
        }
    }

    private static void ValidateSharedCatalogMembership(
        Canon canon,
        List<ValidationViolation> violations)
    {
        const string primaryId = Career.CareerPortfolioPresenter.PrimaryPersonaId;

        var hasSharedProject = canon.Projects.Any(p =>
            p.LinkedPersonaIds.Contains(primaryId)
            && p.LinkedPersonaIds.Any(id => id != primaryId));

        var hasSharedAchievement = canon.Achievements.Any(a =>
            a.PersonaIds.Contains(primaryId)
            && a.PersonaIds.Any(id => id != primaryId));

        if (!hasSharedProject && !hasSharedAchievement)
        {
            violations.Add(new ValidationViolation(
                "VR-027",
                $"At least one project or achievement must be shared between '{primaryId}' and another persona",
                "Persona",
                primaryId));
        }
    }

    private static bool TryParseStructuredDate(string? value, out long sortKey)
    {
        sortKey = 0;
        var parsed = Career.CareerPortfolioPresenter.ParseDate(value);
        if (parsed is null)
        {
            return false;
        }

        sortKey = parsed.Value;
        return true;
    }

    private static bool TryParseYear(string date, out int year)
    {
        year = 0;
        var match = YearRegex().Match(date);
        return match.Success && int.TryParse(match.Value, out year);
    }

    private static void ValidateArticlesAndGalleries(
        Canon canon,
        HashSet<string> personaIds,
        List<ValidationViolation> violations)
    {
        const string turpinEnterprisesId = "turpin-enterprises";
        const string primaryAuthorId = "dick-turpin";
        const string blackBessProjectId = "black-bess-route-optimiser";

        var teOrg = canon.Organisations.FirstOrDefault(o => o.Id == turpinEnterprisesId);
        var teMemberIds = teOrg?.MemberPersonaIds.ToHashSet() ?? [];
        var projectIds = canon.Projects.Select(p => p.Id).ToHashSet();
        var casesById = canon.Cases.ToDictionary(c => c.CaseId);

        var articleIds = new HashSet<string>();
        foreach (var article in canon.Articles)
        {
            if (!articleIds.Add(article.Id))
            {
                violations.Add(new ValidationViolation(
                    "VR-028",
                    $"Duplicate article id '{article.Id}'",
                    "Article",
                    article.Id));
            }

            if (string.IsNullOrWhiteSpace(article.Title) || string.IsNullOrWhiteSpace(article.Body))
            {
                violations.Add(new ValidationViolation(
                    "VR-028",
                    $"Article '{article.Id}' requires non-empty title and body",
                    "Article",
                    article.Id));
            }

            if (!personaIds.Contains(article.AuthorPersonaId))
            {
                violations.Add(new ValidationViolation(
                    "VR-029",
                    $"Article '{article.Id}' references unknown author '{article.AuthorPersonaId}'",
                    "Article",
                    article.Id));
            }
            else if (!teMemberIds.Contains(article.AuthorPersonaId))
            {
                violations.Add(new ValidationViolation(
                    "VR-029",
                    $"Article '{article.Id}' author '{article.AuthorPersonaId}' is not a Turpin Enterprises member",
                    "Article",
                    article.Id));
            }

            if (!string.IsNullOrWhiteSpace(article.RelatedProjectId)
                && !projectIds.Contains(article.RelatedProjectId))
            {
                violations.Add(new ValidationViolation(
                    "VR-034",
                    $"Article '{article.Id}' references unknown project '{article.RelatedProjectId}'",
                    "Article",
                    article.Id));
            }

            if (!string.IsNullOrWhiteSpace(article.RelatedCaseId))
            {
                if (!casesById.TryGetValue(article.RelatedCaseId, out var relatedCase))
                {
                    violations.Add(new ValidationViolation(
                        "VR-034",
                        $"Article '{article.Id}' references unknown case '{article.RelatedCaseId}'",
                        "Article",
                        article.Id));
                }
                else if (!string.Equals(relatedCase.AccountId, turpinEnterprisesId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-034",
                        $"Article '{article.Id}' related case '{article.RelatedCaseId}' is not a Turpin Enterprises case",
                        "Article",
                        article.Id));
                }
            }
        }

        var published = canon.Articles.Where(a => !a.Draft).ToList();
        if (published.Count != 10)
        {
            violations.Add(new ValidationViolation(
                "VR-030",
                $"Exactly 10 published articles required, found {published.Count}",
                "Article",
                "articles"));
        }

        var dickCount = published.Count(a => a.AuthorPersonaId == primaryAuthorId);
        if (dickCount != 3)
        {
            violations.Add(new ValidationViolation(
                "VR-030",
                $"Exactly 3 published articles by '{primaryAuthorId}' required, found {dickCount}",
                "Article",
                primaryAuthorId));
        }

        var otherTeCount = published.Count(a =>
            a.AuthorPersonaId != primaryAuthorId && teMemberIds.Contains(a.AuthorPersonaId));
        if (otherTeCount != 7)
        {
            violations.Add(new ValidationViolation(
                "VR-030",
                $"Exactly 7 published articles by other Turpin Enterprises members required, found {otherTeCount}",
                "Article",
                turpinEnterprisesId));
        }

        var blackBessCount = published.Count(a =>
            string.Equals(a.RelatedProjectId, blackBessProjectId, StringComparison.Ordinal));
        if (blackBessCount != 1)
        {
            violations.Add(new ValidationViolation(
                "VR-031",
                $"Exactly one published article must relate to project '{blackBessProjectId}', found {blackBessCount}",
                "Article",
                blackBessProjectId));
        }

        var caseGroups = published
            .Where(a => !string.IsNullOrWhiteSpace(a.RelatedCaseId))
            .GroupBy(a => a.RelatedCaseId!)
            .ToList();
        var teCasePair = caseGroups.FirstOrDefault(g => g.Count() == 2);
        if (teCasePair is null)
        {
            violations.Add(new ValidationViolation(
                "VR-031",
                "Exactly two published articles must share the same related case id",
                "Article",
                "articles"));
        }

        var hasMetadataExample = published.Any(a =>
            a.Tags.Count > 0
            && !string.IsNullOrWhiteSpace(a.FeaturedImage)
            && !string.IsNullOrWhiteSpace(a.Excerpt)
            && a.ShowTableOfContents == true);
        if (!hasMetadataExample)
        {
            violations.Add(new ValidationViolation(
                "VR-032",
                "At least one published article must include tags, featuredImage, excerpt, and showTableOfContents true",
                "Article",
                "articles"));
        }

        var validSubjects = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "team", "workplace", "brand"
        };

        var qualifyingGalleryFound = false;
        foreach (var gallery in canon.Galleries)
        {
            if (!validSubjects.Contains(gallery.Subject))
            {
                violations.Add(new ValidationViolation(
                    "VR-035",
                    $"Gallery '{gallery.Id}' has invalid subject '{gallery.Subject}'",
                    "Gallery",
                    gallery.Id));
            }

            foreach (var image in gallery.Images)
            {
                if (string.IsNullOrWhiteSpace(image.Src))
                {
                    violations.Add(new ValidationViolation(
                        "VR-035",
                        $"Gallery '{gallery.Id}' has an image with empty src",
                        "Gallery",
                        gallery.Id));
                }

                if (string.IsNullOrWhiteSpace(image.Caption) && string.IsNullOrWhiteSpace(image.Alt))
                {
                    violations.Add(new ValidationViolation(
                        "VR-033",
                        $"Gallery '{gallery.Id}' image requires caption or alt text",
                        "Gallery",
                        gallery.Id));
                }
            }

            var meetsGalleryRules = !string.IsNullOrWhiteSpace(gallery.Title)
                && gallery.Images.Count >= 4
                && gallery.Images.All(i =>
                    !string.IsNullOrWhiteSpace(i.Src)
                    && (!string.IsNullOrWhiteSpace(i.Caption) || !string.IsNullOrWhiteSpace(i.Alt)))
                && gallery.Viewer.Enabled;
            if (meetsGalleryRules)
            {
                qualifyingGalleryFound = true;
            }
        }

        if (!qualifyingGalleryFound)
        {
            violations.Add(new ValidationViolation(
                "VR-033",
                "At least one gallery with title, four captioned images, and viewer.enabled true is required",
                "Gallery",
                "galleries"));
        }
    }

    private static readonly HashSet<string> ForbiddenProfessionalExtrasProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "brandTitle", "favicon", "navigation", "sticky", "sections",
        "formEndpoint", "cms", "recentPosts", "experience", "education", "projects", "achievements"
    };

    private static void ValidateProfessionalExtras(
        Canon canon,
        HashSet<string> personaIds,
        List<ValidationViolation> violations)
    {
        var personaById = canon.Personas.ToDictionary(p => p.Id);
        var seenPersonaIds = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var extras in canon.ProfessionalExtras)
        {
            if (!personaIds.Contains(extras.PersonaId))
            {
                violations.Add(new ValidationViolation(
                    "VR-036",
                    $"Professional extras references unknown persona '{extras.PersonaId}'",
                    "ProfessionalExtras",
                    extras.PersonaId));
            }

            if (seenPersonaIds.TryGetValue(extras.PersonaId, out var existingId))
            {
                violations.Add(new ValidationViolation(
                    "VR-037",
                    $"Duplicate professional extras for persona '{extras.PersonaId}' ('{existingId}' and '{extras.PersonaId}')",
                    "ProfessionalExtras",
                    extras.PersonaId));
            }
            else
            {
                seenPersonaIds[extras.PersonaId] = extras.PersonaId;
            }

            if (extras.ExtensionData is not null)
            {
                foreach (var key in extras.ExtensionData.Keys)
                {
                    if (ForbiddenProfessionalExtrasProperties.Contains(key))
                    {
                        violations.Add(new ValidationViolation(
                            "VR-043",
                            $"Professional extras for '{extras.PersonaId}' contains forbidden property '{key}'",
                            "ProfessionalExtras",
                            extras.PersonaId));
                    }
                }
            }

            if (extras.Skills.Count > 0)
            {
                var skillKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var skill in extras.Skills)
                {
                    if (!skillKeys.Add(skill.Trim()))
                    {
                        violations.Add(new ValidationViolation(
                            "VR-038",
                            $"Professional extras for '{extras.PersonaId}' has duplicate skill name '{skill}'",
                            "ProfessionalExtras",
                            extras.PersonaId));
                    }
                }
            }

            if (extras.Socials.Count > 0)
            {
                var networkKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var social in extras.Socials)
                {
                    if (!networkKeys.Add(social.Network.Trim()))
                    {
                        violations.Add(new ValidationViolation(
                            "VR-039",
                            $"Professional extras for '{extras.PersonaId}' has duplicate social network '{social.Network}'",
                            "ProfessionalExtras",
                            extras.PersonaId));
                    }
                }
            }

            if (extras.Contact is not null
                && personaById.TryGetValue(extras.PersonaId, out var persona)
                && !string.Equals(extras.Contact.Email, persona.Email, StringComparison.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-042",
                    $"Professional extras contact email for '{extras.PersonaId}' must match persona email",
                    "ProfessionalExtras",
                    extras.PersonaId));
            }
        }

        ValidatePrimaryProfessionalExtrasVolumes(canon, violations);
    }

    private static void ValidatePrimaryProfessionalExtrasVolumes(
        Canon canon,
        List<ValidationViolation> violations)
    {
        const string primaryId = ProfessionalExtrasPresenter.PrimaryPersonaId;
        var extras = canon.ProfessionalExtras.FirstOrDefault(e => e.PersonaId == primaryId);

        if (extras?.Intro is not { ShortIntro: { Length: > 0 }, Headline: { Length: > 0 }, Subtitle: { Length: > 0 } })
        {
            violations.Add(new ValidationViolation(
                "VR-040",
                $"Primary persona '{primaryId}' requires intro with short intro, headline, and subtitle",
                "Persona",
                primaryId));
        }

        var distinctSkills = extras?.Skills
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count() ?? 0;

        if (extras is null
            || string.IsNullOrWhiteSpace(extras.About)
            || string.IsNullOrWhiteSpace(extras.SkillsHeading)
            || distinctSkills < 5)
        {
            violations.Add(new ValidationViolation(
                "VR-041",
                $"Primary persona '{primaryId}' requires about text, skills heading, and at least 5 distinct skills",
                "Persona",
                primaryId));
        }

        var distinctSocials = extras?.Socials
            .Select(s => s.Network.Trim())
            .Where(n => n.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count() ?? 0;

        if (extras?.Contact is not { Copy: { Length: > 0 }, Email: { Length: > 0 } }
            || distinctSocials < 3)
        {
            violations.Add(new ValidationViolation(
                "VR-042",
                $"Primary persona '{primaryId}' requires contact copy, matching email, and at least 3 distinct social networks",
                "Persona",
                primaryId));
        }
    }

    private const string TurpinEnterprisesId = "turpin-enterprises";
    private const string PalmerIdentityVaultId = "palmer-identity-vault";
    private const string BlackBessRouteOptimiserId = "black-bess-route-optimiser";

    private static readonly HashSet<string> AllowedExpenseStatuses = new(StringComparer.Ordinal)
    {
        "Draft", "Submitted", "Approved", "Rejected"
    };

    private static readonly HashSet<string> AllowedProjectTaskStatuses = new(StringComparer.Ordinal)
    {
        "Active", "Completed", "Hidden"
    };

    private static void ValidateExpenses(
        Canon canon,
        HashSet<string> personaIds,
        List<ValidationViolation> violations)
    {
        var projectsById = canon.Projects.ToDictionary(p => p.Id);
        var taxRatesById = canon.TaxRates.ToDictionary(t => t.TaxRateId);
        var personasById = canon.Personas.ToDictionary(p => p.Id);

        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        var hasReceipt = false;
        var hasUnbillablePalmer = false;
        var hasCrossProjectRebill = false;

        foreach (var expense in canon.Expenses)
        {
            if (!seenIds.Add(expense.ExpenseId))
            {
                violations.Add(new ValidationViolation(
                    "VR-100",
                    $"Duplicate expense id '{expense.ExpenseId}'",
                    "Expense",
                    expense.ExpenseId));
            }

            if (!AllowedExpenseStatuses.Contains(expense.Status))
            {
                violations.Add(new ValidationViolation(
                    "VR-101",
                    $"Expense status '{expense.Status}' is not allowed",
                    "Expense",
                    expense.ExpenseId));
            }

            if (!string.Equals(expense.Currency, "GBP", StringComparison.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-101",
                    $"Expense currency '{expense.Currency}' must be GBP",
                    "Expense",
                    expense.ExpenseId));
            }

            if (!personaIds.Contains(expense.PersonaId))
            {
                violations.Add(new ValidationViolation(
                    "VR-101",
                    $"Expense '{expense.ExpenseId}' references unknown persona '{expense.PersonaId}'",
                    "Expense",
                    expense.ExpenseId));
            }
            else if (!personasById[expense.PersonaId].OrganisationIds.Contains(TurpinEnterprisesId))
            {
                violations.Add(new ValidationViolation(
                    "VR-101",
                    $"Expense '{expense.ExpenseId}' submitter '{expense.PersonaId}' must be a member of '{TurpinEnterprisesId}'",
                    "Expense",
                    expense.ExpenseId));
            }

            if (!taxRatesById.TryGetValue(expense.TaxRateId, out var taxRate))
            {
                violations.Add(new ValidationViolation(
                    "VR-101",
                    $"Expense '{expense.ExpenseId}' references unknown tax rate '{expense.TaxRateId}'",
                    "Expense",
                    expense.ExpenseId));
            }
            else
            {
                var expectedTax = RoundQuoteLineTax(expense.AmountExTax, taxRate.Percentage);
                if (expense.TaxAmount != expectedTax)
                {
                    violations.Add(new ValidationViolation(
                        "VR-101",
                        $"Expense '{expense.ExpenseId}' taxAmount {expense.TaxAmount} does not match VAT on amountExTax ({expectedTax})",
                        "Expense",
                        expense.ExpenseId));
                }
            }

            var expectedTotal = Math.Round(expense.AmountExTax + expense.TaxAmount, 2, MidpointRounding.AwayFromZero);
            if (expense.Total != expectedTotal)
            {
                violations.Add(new ValidationViolation(
                    "VR-101",
                    $"Expense '{expense.ExpenseId}' total {expense.Total} does not equal amountExTax + tax ({expectedTotal})",
                    "Expense",
                    expense.ExpenseId));
            }

            if (!string.IsNullOrWhiteSpace(expense.ProjectId)
                && !projectsById.ContainsKey(expense.ProjectId))
            {
                violations.Add(new ValidationViolation(
                    "VR-101",
                    $"Expense '{expense.ExpenseId}' references unknown project '{expense.ProjectId}'",
                    "Expense",
                    expense.ExpenseId));
            }

            if (!string.IsNullOrWhiteSpace(expense.BillableToProjectId))
            {
                if (!expense.Billable)
                {
                    violations.Add(new ValidationViolation(
                        "VR-101",
                        $"Expense '{expense.ExpenseId}' cannot set billableToProjectId when billable is false",
                        "Expense",
                        expense.ExpenseId));
                }
                else if (!projectsById.ContainsKey(expense.BillableToProjectId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-101",
                        $"Expense '{expense.ExpenseId}' references unknown billableToProjectId '{expense.BillableToProjectId}'",
                        "Expense",
                        expense.ExpenseId));
                }
                else if (expense.MarkupPercent is null)
                {
                    violations.Add(new ValidationViolation(
                        "VR-101",
                        $"Expense '{expense.ExpenseId}' requires markupPercent when billableToProjectId is set",
                        "Expense",
                        expense.ExpenseId));
                }
            }
            else if (expense.MarkupPercent is not null)
            {
                violations.Add(new ValidationViolation(
                    "VR-101",
                    $"Expense '{expense.ExpenseId}' cannot set markupPercent without billableToProjectId",
                    "Expense",
                    expense.ExpenseId));
            }

            if (expense.HasReceipt == true)
            {
                hasReceipt = true;
                if (string.IsNullOrWhiteSpace(expense.ReceiptFile))
                {
                    violations.Add(new ValidationViolation(
                        "VR-106",
                        $"Expense '{expense.ExpenseId}' requires receiptFile when hasReceipt is true",
                        "Expense",
                        expense.ExpenseId));
                }
                else if (!IsValidCanonRelativePath(expense.ReceiptFile))
                {
                    violations.Add(new ValidationViolation(
                        "VR-106",
                        $"Expense '{expense.ExpenseId}' receiptFile must be a safe relative path under canon",
                        "Expense",
                        expense.ExpenseId));
                }
            }
            else if (!string.IsNullOrWhiteSpace(expense.ReceiptFile))
            {
                violations.Add(new ValidationViolation(
                    "VR-106",
                    $"Expense '{expense.ExpenseId}' cannot set receiptFile when hasReceipt is false or omitted",
                    "Expense",
                    expense.ExpenseId));
            }

            if (expense.IsCapitalPurchase == true && string.IsNullOrWhiteSpace(expense.CapitalAssetId))
            {
                violations.Add(new ValidationViolation(
                    "VR-115",
                    $"Expense '{expense.ExpenseId}' requires capitalAssetId when isCapitalPurchase is true",
                    "Expense",
                    expense.ExpenseId));
            }

            if (!string.IsNullOrWhiteSpace(expense.CapitalAssetId)
                && !canon.CapitalAssets.Any(a => a.CapitalAssetId == expense.CapitalAssetId))
            {
                violations.Add(new ValidationViolation(
                    "VR-115",
                    $"Expense '{expense.ExpenseId}' references unknown capitalAssetId '{expense.CapitalAssetId}'",
                    "Expense",
                    expense.ExpenseId));
            }

            if (!expense.Billable && expense.ProjectId == PalmerIdentityVaultId)
            {
                hasUnbillablePalmer = true;
            }

            if (expense.Billable
                && expense.ProjectId == BlackBessRouteOptimiserId
                && expense.BillableToProjectId == PalmerIdentityVaultId)
            {
                hasCrossProjectRebill = true;
            }
        }

        if (canon.Expenses.Count < 6)
        {
            violations.Add(new ValidationViolation(
                "VR-100",
                $"At least 6 expenses required, found {canon.Expenses.Count}",
                "Expense",
                "expenses"));
        }

        if (!hasReceipt)
        {
            violations.Add(new ValidationViolation(
                "VR-102",
                "At least one expense must set hasReceipt for downstream attachment probes",
                "Expense",
                "expenses"));
        }

        if (!hasUnbillablePalmer)
        {
            violations.Add(new ValidationViolation(
                "VR-102",
                "At least one unbillable expense must reference palmer-identity-vault",
                "Expense",
                "expenses"));
        }

        if (!hasCrossProjectRebill)
        {
            violations.Add(new ValidationViolation(
                "VR-102",
                "At least one billable expense must cost black-bess-route-optimiser and rebill to palmer-identity-vault",
                "Expense",
                "expenses"));
        }

    }

    private static void ValidateProjectTasks(
        Canon canon,
        List<ValidationViolation> violations)
    {
        var projectIds = canon.Projects.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        var taskCounts = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var task in canon.ProjectTasks)
        {
            if (!seenIds.Add(task.TaskId))
            {
                violations.Add(new ValidationViolation(
                    "VR-103",
                    $"Duplicate project task id '{task.TaskId}'",
                    "ProjectTask",
                    task.TaskId));
            }

            if (!AllowedProjectTaskStatuses.Contains(task.Status))
            {
                violations.Add(new ValidationViolation(
                    "VR-103",
                    $"Project task status '{task.Status}' is not allowed",
                    "ProjectTask",
                    task.TaskId));
            }

            if (!projectIds.Contains(task.ProjectId))
            {
                violations.Add(new ValidationViolation(
                    "VR-103",
                    $"Project task '{task.TaskId}' references unknown project '{task.ProjectId}'",
                    "ProjectTask",
                    task.TaskId));
            }
            else
            {
                taskCounts.TryGetValue(task.ProjectId, out var count);
                taskCounts[task.ProjectId] = count + 1;
            }
        }

        if (canon.ProjectTasks.Count < 4)
        {
            violations.Add(new ValidationViolation(
                "VR-103",
                $"At least 4 project tasks required, found {canon.ProjectTasks.Count}",
                "ProjectTask",
                "projectTasks"));
        }

        foreach (var projectId in new[] { PalmerIdentityVaultId, BlackBessRouteOptimiserId })
        {
            if (!taskCounts.TryGetValue(projectId, out var count) || count < 2)
            {
                violations.Add(new ValidationViolation(
                    "VR-103",
                    $"Project '{projectId}' must have at least 2 tasks, found {count}",
                    "ProjectTask",
                    projectId));
            }
        }
    }

    private static void ValidateTimeslips(
        Canon canon,
        HashSet<string> personaIds,
        List<ValidationViolation> violations)
    {
        var tasksById = new Dictionary<string, ProjectTask>(StringComparer.Ordinal);
        foreach (var task in canon.ProjectTasks)
        {
            tasksById.TryAdd(task.TaskId, task);
        }
        var projectIds = canon.Projects.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var invoiceIds = canon.Invoices.Select(i => i.InvoiceId).ToHashSet(StringComparer.Ordinal);
        var seenIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var timeslip in canon.Timeslips)
        {
            if (!seenIds.Add(timeslip.TimeslipId))
            {
                violations.Add(new ValidationViolation(
                    "VR-104",
                    $"Duplicate timeslip id '{timeslip.TimeslipId}'",
                    "Timeslip",
                    timeslip.TimeslipId));
            }

            if (!personaIds.Contains(timeslip.PersonaId))
            {
                violations.Add(new ValidationViolation(
                    "VR-104",
                    $"Timeslip '{timeslip.TimeslipId}' references unknown persona '{timeslip.PersonaId}'",
                    "Timeslip",
                    timeslip.TimeslipId));
            }

            if (!projectIds.Contains(timeslip.ProjectId))
            {
                violations.Add(new ValidationViolation(
                    "VR-104",
                    $"Timeslip '{timeslip.TimeslipId}' references unknown project '{timeslip.ProjectId}'",
                    "Timeslip",
                    timeslip.TimeslipId));
            }

            if (!tasksById.TryGetValue(timeslip.TaskId, out var task))
            {
                violations.Add(new ValidationViolation(
                    "VR-104",
                    $"Timeslip '{timeslip.TimeslipId}' references unknown task '{timeslip.TaskId}'",
                    "Timeslip",
                    timeslip.TimeslipId));
            }
            else
            {
                if (task.ProjectId != timeslip.ProjectId)
                {
                    violations.Add(new ValidationViolation(
                        "VR-104",
                        $"Timeslip '{timeslip.TimeslipId}' project must match task '{timeslip.TaskId}' project",
                        "Timeslip",
                        timeslip.TimeslipId));
                }

                if (timeslip.Billable && !task.IsBillable)
                {
                    violations.Add(new ValidationViolation(
                        "VR-104",
                        $"Billable timeslip '{timeslip.TimeslipId}' cannot reference non-billable task '{timeslip.TaskId}'",
                        "Timeslip",
                        timeslip.TimeslipId));
                }
            }

            if (timeslip.Hours <= 0 || timeslip.Hours > 24)
            {
                violations.Add(new ValidationViolation(
                    "VR-104",
                    $"Timeslip '{timeslip.TimeslipId}' hours {timeslip.Hours} must be greater than 0 and at most 24",
                    "Timeslip",
                    timeslip.TimeslipId));
            }

            if (!string.IsNullOrWhiteSpace(timeslip.InvoiceId) && !invoiceIds.Contains(timeslip.InvoiceId))
            {
                violations.Add(new ValidationViolation(
                    "VR-104",
                    $"Timeslip '{timeslip.TimeslipId}' references unknown invoice '{timeslip.InvoiceId}'",
                    "Timeslip",
                    timeslip.TimeslipId));
            }
        }

        if (canon.Timeslips.Count < 4)
        {
            violations.Add(new ValidationViolation(
                "VR-104",
                $"At least 4 timeslips required, found {canon.Timeslips.Count}",
                "Timeslip",
                "timeslips"));
        }
    }

    private static void ValidateProjectBillingRates(
        Canon canon,
        List<ValidationViolation> violations)
    {
        var projectsById = canon.Projects.ToDictionary(p => p.Id);
        foreach (var projectId in new[] { PalmerIdentityVaultId, BlackBessRouteOptimiserId })
        {
            if (!projectsById.TryGetValue(projectId, out var project)
                || project.BillingRatePerHour is not > 0)
            {
                violations.Add(new ValidationViolation(
                    "VR-105",
                    $"Project '{projectId}' requires billingRatePerHour greater than zero",
                    "Project",
                    projectId));
            }
        }

        var palmerLineCount = CountDocumentLineProjectRefs(
            canon,
            PalmerIdentityVaultId);
        if (palmerLineCount < 3)
        {
            violations.Add(new ValidationViolation(
                "VR-105",
                $"At least 3 quote, sales-order, or invoice lines must reference '{PalmerIdentityVaultId}', found {palmerLineCount}",
                "Project",
                PalmerIdentityVaultId));
        }

        var bessBillLineCount = CountBillLineProjectRefs(canon, BlackBessRouteOptimiserId);
        if (bessBillLineCount < 3)
        {
            violations.Add(new ValidationViolation(
                "VR-105",
                $"At least 3 bill lines must reference '{BlackBessRouteOptimiserId}', found {bessBillLineCount}",
                "Project",
                BlackBessRouteOptimiserId));
        }
    }

    private static readonly HashSet<string> AllowedRebillTypes = new(StringComparer.Ordinal)
    {
        "cost", "markup", "price"
    };

    private static readonly HashSet<string> AllowedVatStatuses = new(StringComparer.Ordinal)
    {
        "standard", "reduced", "zero", "out_of_scope"
    };

    private static readonly HashSet<string> AllowedRecurringStatuses = new(StringComparer.Ordinal)
    {
        "Draft", "Active"
    };

    private static bool IsValidCanonRelativePath(string path) =>
        !path.StartsWith('/') && !path.Contains("..", StringComparison.Ordinal)
        && path.StartsWith("fixtures/", StringComparison.Ordinal);

    private static void ValidateBillLineRebillFields(
        string billId,
        BillLine line,
        Dictionary<string, Project> projectsById,
        List<ValidationViolation> violations)
    {
        var hasRebillType = !string.IsNullOrWhiteSpace(line.RebillType);
        var hasRebillFactor = line.RebillFactor is not null;
        var hasRebillTo = !string.IsNullOrWhiteSpace(line.RebillToProjectId);

        if (!hasRebillType && !hasRebillFactor && !hasRebillTo)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(line.ProjectId))
        {
            violations.Add(new ValidationViolation(
                "VR-108",
                $"Bill '{billId}' line cannot set rebill fields without projectId",
                "Bill",
                billId));
            return;
        }

        if (hasRebillType && !AllowedRebillTypes.Contains(line.RebillType!))
        {
            violations.Add(new ValidationViolation(
                "VR-108",
                $"Bill '{billId}' line rebillType '{line.RebillType}' is not allowed",
                "Bill",
                billId));
        }

        if (hasRebillTo)
        {
            if (!hasRebillType)
            {
                violations.Add(new ValidationViolation(
                    "VR-108",
                    $"Bill '{billId}' line requires rebillType when rebillToProjectId is set",
                    "Bill",
                    billId));
            }
            else if (!projectsById.ContainsKey(line.RebillToProjectId!))
            {
                violations.Add(new ValidationViolation(
                    "VR-108",
                    $"Bill '{billId}' line references unknown rebillToProjectId '{line.RebillToProjectId}'",
                    "Bill",
                    billId));
            }
        }

        if (hasRebillType && line.RebillType is "markup" or "price" && line.RebillFactor is null)
        {
            violations.Add(new ValidationViolation(
                "VR-108",
                $"Bill '{billId}' line requires rebillFactor when rebillType is markup or price",
                "Bill",
                billId));
        }
    }

    private static bool DocumentFullyReferencesProject(
        string? headerProjectId,
        IEnumerable<string?> lineProjectIds,
        string projectId) =>
        string.Equals(headerProjectId, projectId, StringComparison.Ordinal)
        || lineProjectIds.All(id => string.Equals(id, projectId, StringComparison.Ordinal));

    private static void ValidatePalmerWorkspace(Canon canon, List<ValidationViolation> violations)
    {
        const string quoteId = "quote-005";
        const string salesOrderId = "so-005";
        const string invoiceId = "inv-003";

        var quote = canon.Quotes.FirstOrDefault(q => q.QuoteId == quoteId);
        var salesOrder = canon.SalesOrders.FirstOrDefault(s => s.SalesOrderId == salesOrderId);
        var invoice = canon.Invoices.FirstOrDefault(i => i.InvoiceId == invoiceId);

        if (quote is not null
            && !DocumentFullyReferencesProject(
                quote.ProjectId,
                quote.Lines.Select(l => l.ProjectId),
                PalmerIdentityVaultId))
        {
            violations.Add(new ValidationViolation(
                "VR-107",
                $"Quote '{quoteId}' must reference palmer-identity-vault on the header or every line",
                "Quote",
                quoteId));
        }

        if (salesOrder is not null
            && !DocumentFullyReferencesProject(
                salesOrder.ProjectId,
                salesOrder.Lines.Select(l => l.ProjectId),
                PalmerIdentityVaultId))
        {
            violations.Add(new ValidationViolation(
                "VR-107",
                $"Sales order '{salesOrderId}' must reference palmer-identity-vault on the header or every line",
                "SalesOrder",
                salesOrderId));
        }

        if (invoice is not null
            && !DocumentFullyReferencesProject(
                invoice.ProjectId,
                invoice.Lines.Select(l => l.ProjectId),
                PalmerIdentityVaultId))
        {
            violations.Add(new ValidationViolation(
                "VR-107",
                $"Invoice '{invoiceId}' must reference palmer-identity-vault on the header or every line",
                "Invoice",
                invoiceId));
        }

        var hasOpenPalmerEstimate = canon.Quotes.Any(q =>
            (string.Equals(q.Status, "Sent", StringComparison.Ordinal)
             || string.Equals(q.Status, "Draft", StringComparison.Ordinal))
            && (string.Equals(q.ProjectId, PalmerIdentityVaultId, StringComparison.Ordinal)
                || q.Lines.Any(l => string.Equals(l.ProjectId, PalmerIdentityVaultId, StringComparison.Ordinal))));

        if (!hasOpenPalmerEstimate)
        {
            violations.Add(new ValidationViolation(
                "VR-107",
                "At least one Draft or Sent quote must reference palmer-identity-vault",
                "Quote",
                "quotes"));
        }

        var hasMarkupRebillBill = canon.Bills
            .SelectMany(b => b.Lines)
            .Any(l => l.RebillType == "markup" && l.RebillFactor is > 0 && l.ProjectId == PalmerIdentityVaultId);
        var hasCrossRebillBill = canon.Bills
            .SelectMany(b => b.Lines)
            .Any(l => l.ProjectId == BlackBessRouteOptimiserId
                      && l.RebillToProjectId == PalmerIdentityVaultId);
        var hasCostOnlyBillLine = canon.Bills
            .SelectMany(b => b.Lines)
            .Any(l => !string.IsNullOrWhiteSpace(l.ProjectId)
                      && string.IsNullOrWhiteSpace(l.RebillType)
                      && string.IsNullOrWhiteSpace(l.RebillToProjectId));

        if (!hasMarkupRebillBill || !hasCrossRebillBill || !hasCostOnlyBillLine)
        {
            violations.Add(new ValidationViolation(
                "VR-108",
                "Bill lines must include Palmer markup rebill, cross-project Black Bess to Palmer rebill, and cost-only project line",
                "Bill",
                "bills"));
        }
    }

    private static void ValidateNotes(
        Canon canon,
        HashSet<string> personaIds,
        List<ValidationViolation> violations)
    {
        var projectIds = canon.Projects.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var hasTurpinContact = false;
        var hasPalmerProject = false;

        foreach (var note in canon.Notes)
        {
            if (!seen.Add(note.NoteId))
            {
                violations.Add(new ValidationViolation(
                    "VR-109",
                    $"Duplicate note id '{note.NoteId}'",
                    "CanonNote",
                    note.NoteId));
            }

            if (string.IsNullOrWhiteSpace(note.ContactId) && string.IsNullOrWhiteSpace(note.ProjectId))
            {
                violations.Add(new ValidationViolation(
                    "VR-109",
                    $"Note '{note.NoteId}' requires contactId or projectId",
                    "CanonNote",
                    note.NoteId));
            }

            if (!string.IsNullOrWhiteSpace(note.ContactId) && !personaIds.Contains(note.ContactId))
            {
                violations.Add(new ValidationViolation(
                    "VR-109",
                    $"Note '{note.NoteId}' references unknown contact '{note.ContactId}'",
                    "CanonNote",
                    note.NoteId));
            }

            if (!string.IsNullOrWhiteSpace(note.ProjectId))
            {
                if (!projectIds.Contains(note.ProjectId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-109",
                        $"Note '{note.NoteId}' references unknown project '{note.ProjectId}'",
                        "CanonNote",
                        note.NoteId));
                }
                else if (note.ProjectId == PalmerIdentityVaultId)
                {
                    hasPalmerProject = true;
                }
            }

            if (note.ContactId == "dick-turpin")
            {
                hasTurpinContact = true;
            }
        }

        if (canon.Notes.Count < 2)
        {
            violations.Add(new ValidationViolation(
                "VR-109",
                "At least 2 accounting notes required",
                "CanonNote",
                "notes"));
        }

        if (!hasTurpinContact || !hasPalmerProject)
        {
            violations.Add(new ValidationViolation(
                "VR-109",
                "Notes must include one Turpin Enterprises contact note and one Palmer project note",
                "CanonNote",
                "notes"));
        }
    }

    private static void ValidateBankAccounts(Canon canon, List<ValidationViolation> violations)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var account in canon.BankAccounts)
        {
            if (!seen.Add(account.BankAccountId))
            {
                violations.Add(new ValidationViolation(
                    "VR-110",
                    $"Duplicate bank account id '{account.BankAccountId}'",
                    "BankAccount",
                    account.BankAccountId));
            }

            if (!string.Equals(account.Currency, "GBP", StringComparison.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-110",
                    $"Bank account '{account.BankAccountId}' currency must be GBP",
                    "BankAccount",
                    account.BankAccountId));
            }
        }

        if (canon.BankAccounts.Count < 2)
        {
            violations.Add(new ValidationViolation(
                "VR-110",
                "At least 2 bank accounts required",
                "BankAccount",
                "bankAccounts"));
        }
    }

    private static void ValidateBankTransactionExplanations(
        Canon canon,
        List<ValidationViolation> violations)
    {
        var projectIds = canon.Projects.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        var invoiceIds = canon.Invoices.Select(i => i.InvoiceId).ToHashSet(StringComparer.Ordinal);
        var billIds = canon.Bills.Select(b => b.BillId).ToHashSet(StringComparer.Ordinal);
        var bankAccountIds = canon.BankAccounts.Select(b => b.BankAccountId).ToHashSet(StringComparer.Ordinal);
        var capitalAssetIds = canon.CapitalAssets.Select(a => a.CapitalAssetId).ToHashSet(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        var hasCategory = false;
        var hasProjectRebill = false;
        var hasInvoice = false;
        var hasBill = false;
        var hasTransfer = false;

        foreach (var explanation in canon.BankTransactionExplanations)
        {
            if (!seen.Add(explanation.ExplanationId))
            {
                violations.Add(new ValidationViolation(
                    "VR-111",
                    $"Duplicate explanation id '{explanation.ExplanationId}'",
                    "BankTransactionExplanation",
                    explanation.ExplanationId));
            }

            if (explanation.GrossValue == 0)
            {
                violations.Add(new ValidationViolation(
                    "VR-111",
                    $"Explanation '{explanation.ExplanationId}' grossValue must not be zero",
                    "BankTransactionExplanation",
                    explanation.ExplanationId));
            }

            if (!string.IsNullOrWhiteSpace(explanation.ProjectId)
                && !projectIds.Contains(explanation.ProjectId))
            {
                violations.Add(new ValidationViolation(
                    "VR-111",
                    $"Explanation '{explanation.ExplanationId}' references unknown project",
                    "BankTransactionExplanation",
                    explanation.ExplanationId));
            }

            if (!string.IsNullOrWhiteSpace(explanation.InvoiceId))
            {
                hasInvoice = true;
                if (!invoiceIds.Contains(explanation.InvoiceId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-111",
                        $"Explanation '{explanation.ExplanationId}' references unknown invoice",
                        "BankTransactionExplanation",
                        explanation.ExplanationId));
                }
            }

            if (!string.IsNullOrWhiteSpace(explanation.BillId))
            {
                hasBill = true;
                if (!billIds.Contains(explanation.BillId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-111",
                        $"Explanation '{explanation.ExplanationId}' references unknown bill",
                        "BankTransactionExplanation",
                        explanation.ExplanationId));
                }
            }

            if (!string.IsNullOrWhiteSpace(explanation.FromBankAccountId)
                || !string.IsNullOrWhiteSpace(explanation.ToBankAccountId))
            {
                hasTransfer = true;
                if (!bankAccountIds.Contains(explanation.FromBankAccountId ?? string.Empty)
                    || !bankAccountIds.Contains(explanation.ToBankAccountId ?? string.Empty)
                    || string.Equals(explanation.FromBankAccountId, explanation.ToBankAccountId, StringComparison.Ordinal))
                {
                    violations.Add(new ValidationViolation(
                        "VR-111",
                        $"Explanation '{explanation.ExplanationId}' transfer must use two distinct bank accounts",
                        "BankTransactionExplanation",
                        explanation.ExplanationId));
                }
            }

            if (!string.IsNullOrWhiteSpace(explanation.SpendCategory) && string.IsNullOrWhiteSpace(explanation.ProjectId))
            {
                hasCategory = true;
            }

            if (!string.IsNullOrWhiteSpace(explanation.ProjectId)
                && explanation.RebillType == "markup"
                && explanation.RebillFactor is > 0)
            {
                hasProjectRebill = true;
            }

            if (explanation.IsCapitalPurchase == true)
            {
                if (string.IsNullOrWhiteSpace(explanation.CapitalAssetId)
                    || !capitalAssetIds.Contains(explanation.CapitalAssetId))
                {
                    violations.Add(new ValidationViolation(
                        "VR-115",
                        $"Explanation '{explanation.ExplanationId}' capital purchase requires valid capitalAssetId",
                        "BankTransactionExplanation",
                        explanation.ExplanationId));
                }
            }
        }

        if (!hasCategory || !hasProjectRebill || !hasInvoice || !hasBill || !hasTransfer)
        {
            violations.Add(new ValidationViolation(
                "VR-111",
                "Bank explanations must cover category spend, project markup rebill, invoice receipt, bill payment, and transfer",
                "BankTransactionExplanation",
                "bankTransactionExplanations"));
        }
    }

    private static void ValidateCreditNoteReconciliations(Canon canon, List<ValidationViolation> violations)
    {
        var creditNotesById = canon.CreditNotes.ToDictionary(c => c.CreditNoteId);
        var invoicesById = canon.Invoices.ToDictionary(i => i.InvoiceId);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var reconciliation in canon.CreditNoteReconciliations)
        {
            if (!seen.Add(reconciliation.ReconciliationId))
            {
                violations.Add(new ValidationViolation(
                    "VR-112",
                    $"Duplicate reconciliation id '{reconciliation.ReconciliationId}'",
                    "CreditNoteReconciliation",
                    reconciliation.ReconciliationId));
            }

            if (reconciliation.GrossValue <= 1)
            {
                violations.Add(new ValidationViolation(
                    "VR-112",
                    $"Reconciliation '{reconciliation.ReconciliationId}' grossValue must be greater than 1",
                    "CreditNoteReconciliation",
                    reconciliation.ReconciliationId));
            }

            if (!creditNotesById.TryGetValue(reconciliation.CreditNoteId, out var creditNote))
            {
                violations.Add(new ValidationViolation(
                    "VR-112",
                    $"Reconciliation references unknown credit note '{reconciliation.CreditNoteId}'",
                    "CreditNoteReconciliation",
                    reconciliation.ReconciliationId));
                continue;
            }

            if (!invoicesById.TryGetValue(reconciliation.InvoiceId, out var invoice))
            {
                violations.Add(new ValidationViolation(
                    "VR-112",
                    $"Reconciliation references unknown invoice '{reconciliation.InvoiceId}'",
                    "CreditNoteReconciliation",
                    reconciliation.ReconciliationId));
                continue;
            }

            if (!string.Equals(creditNote.AccountId, invoice.AccountId, StringComparison.Ordinal))
            {
                violations.Add(new ValidationViolation(
                    "VR-112",
                    $"Reconciliation '{reconciliation.ReconciliationId}' credit note and invoice must share accountId",
                    "CreditNoteReconciliation",
                    reconciliation.ReconciliationId));
            }

            if (reconciliation.GrossValue > invoice.AmountDue)
            {
                violations.Add(new ValidationViolation(
                    "VR-112",
                    $"Reconciliation '{reconciliation.ReconciliationId}' grossValue exceeds invoice amountDue",
                    "CreditNoteReconciliation",
                    reconciliation.ReconciliationId));
            }
        }

        if (canon.CreditNoteReconciliations.Count < 1)
        {
            violations.Add(new ValidationViolation(
                "VR-112",
                "At least one credit note reconciliation required",
                "CreditNoteReconciliation",
                "creditNoteReconciliations"));
        }
    }

    private static void ValidatePriceListItems(Canon canon, List<ValidationViolation> violations)
    {
        var productIds = canon.Products.Select(p => p.ProductId).ToHashSet(StringComparer.Ordinal);
        var stockIds = canon.StockItems.Select(s => s.StockItemId).ToHashSet(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var item in canon.PriceListItems)
        {
            if (!seen.Add(item.PriceListItemId))
            {
                violations.Add(new ValidationViolation(
                    "VR-113",
                    $"Duplicate price list item id '{item.PriceListItemId}'",
                    "PriceListItem",
                    item.PriceListItemId));
            }

            if (!AllowedVatStatuses.Contains(item.VatStatus))
            {
                violations.Add(new ValidationViolation(
                    "VR-113",
                    $"Price list item '{item.PriceListItemId}' vatStatus is not allowed",
                    "PriceListItem",
                    item.PriceListItemId));
            }

            if (item.Price < 0)
            {
                violations.Add(new ValidationViolation(
                    "VR-113",
                    $"Price list item '{item.PriceListItemId}' price must be non-negative",
                    "PriceListItem",
                    item.PriceListItemId));
            }

            if (!string.IsNullOrWhiteSpace(item.ProductId) && !productIds.Contains(item.ProductId))
            {
                violations.Add(new ValidationViolation(
                    "VR-113",
                    $"Price list item '{item.PriceListItemId}' references unknown product",
                    "PriceListItem",
                    item.PriceListItemId));
            }

            if (!string.IsNullOrWhiteSpace(item.StockItemId) && !stockIds.Contains(item.StockItemId))
            {
                violations.Add(new ValidationViolation(
                    "VR-113",
                    $"Price list item '{item.PriceListItemId}' references unknown stockItemId",
                    "PriceListItem",
                    item.PriceListItemId));
            }
        }

        if (canon.PriceListItems.Count < 4)
        {
            violations.Add(new ValidationViolation(
                "VR-113",
                "At least 4 price list items required",
                "PriceListItem",
                "priceListItems"));
        }
    }

    private static void ValidateCapitalAssetsAndPurchases(Canon canon, List<ValidationViolation> violations)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var hasDisposed = false;
        var hasPurchaseLink = false;

        foreach (var asset in canon.CapitalAssets)
        {
            if (!seen.Add(asset.CapitalAssetId))
            {
                violations.Add(new ValidationViolation(
                    "VR-115",
                    $"Duplicate capital asset id '{asset.CapitalAssetId}'",
                    "CapitalAsset",
                    asset.CapitalAssetId));
            }

            if (!string.IsNullOrWhiteSpace(asset.DisposedOn))
            {
                hasDisposed = true;
                if (!TryCompareDates(asset.PurchasedOn, asset.DisposedOn, out var disposalOrder) || disposalOrder > 0)
                {
                    violations.Add(new ValidationViolation(
                        "VR-115",
                        $"Capital asset '{asset.CapitalAssetId}' disposedOn must be on or after purchasedOn",
                        "CapitalAsset",
                        asset.CapitalAssetId));
                }
            }
        }

        if (canon.BankTransactionExplanations.Any(e => e.IsCapitalPurchase == true))
        {
            hasPurchaseLink = true;
        }

        if (canon.Expenses.Any(e => e.IsCapitalPurchase == true))
        {
            hasPurchaseLink = true;
        }

        if (!hasDisposed)
        {
            violations.Add(new ValidationViolation(
                "VR-115",
                "At least one capital asset must set disposedOn",
                "CapitalAsset",
                "capitalAssets"));
        }

        if (!hasPurchaseLink)
        {
            violations.Add(new ValidationViolation(
                "VR-115",
                "At least one expense or bank explanation must flag a capital purchase",
                "CapitalAsset",
                "capitalAssets"));
        }

        if (canon.CapitalAssets.Count < 2)
        {
            violations.Add(new ValidationViolation(
                "VR-115",
                "At least 2 capital assets required",
                "CapitalAsset",
                "capitalAssets"));
        }
    }

    private static void ValidateReferenceAccountingDatasets(
        Canon canon,
        HashSet<string> personaIds,
        HashSet<string> organisationIds,
        List<ValidationViolation> violations)
    {
        var projectIds = canon.Projects.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);

        if (canon.StockItems.Count < 1)
        {
            violations.Add(new ValidationViolation(
                "VR-116",
                "At least one stock item required for reference dataset coverage",
                "StockItem",
                "stockItems"));
        }

        if (canon.RecurringInvoices.Count < 1)
        {
            violations.Add(new ValidationViolation(
                "VR-116",
                "At least one recurring invoice required for reference dataset coverage",
                "RecurringInvoice",
                "recurringInvoices"));
        }

        foreach (var recurring in canon.RecurringInvoices)
        {
            if (!organisationIds.Contains(recurring.AccountId))
            {
                violations.Add(new ValidationViolation(
                    "VR-116",
                    $"Recurring invoice '{recurring.RecurringInvoiceId}' references unknown account",
                    "RecurringInvoice",
                    recurring.RecurringInvoiceId));
            }

            if (!AllowedRecurringStatuses.Contains(recurring.Status))
            {
                violations.Add(new ValidationViolation(
                    "VR-116",
                    $"Recurring invoice '{recurring.RecurringInvoiceId}' status is not allowed",
                    "RecurringInvoice",
                    recurring.RecurringInvoiceId));
            }

            if (!string.IsNullOrWhiteSpace(recurring.ContactId) && !personaIds.Contains(recurring.ContactId))
            {
                violations.Add(new ValidationViolation(
                    "VR-116",
                    $"Recurring invoice '{recurring.RecurringInvoiceId}' references unknown contact",
                    "RecurringInvoice",
                    recurring.RecurringInvoiceId));
            }

            if (!string.IsNullOrWhiteSpace(recurring.ProjectId) && !projectIds.Contains(recurring.ProjectId))
            {
                violations.Add(new ValidationViolation(
                    "VR-116",
                    $"Recurring invoice '{recurring.RecurringInvoiceId}' references unknown project",
                    "RecurringInvoice",
                    recurring.RecurringInvoiceId));
            }
        }
    }

    private static int CountDocumentLineProjectRefs(Canon canon, string projectId)
    {
        var count = 0;
        foreach (var quote in canon.Quotes)
        {
            count += quote.Lines.Count(line => string.Equals(line.ProjectId, projectId, StringComparison.Ordinal));
        }

        foreach (var salesOrder in canon.SalesOrders)
        {
            count += salesOrder.Lines.Count(line => string.Equals(line.ProjectId, projectId, StringComparison.Ordinal));
        }

        foreach (var invoice in canon.Invoices)
        {
            count += invoice.Lines.Count(line => string.Equals(line.ProjectId, projectId, StringComparison.Ordinal));
        }

        return count;
    }

    private static int CountBillLineProjectRefs(Canon canon, string projectId)
    {
        var count = 0;
        foreach (var bill in canon.Bills)
        {
            count += bill.Lines.Count(line => string.Equals(line.ProjectId, projectId, StringComparison.Ordinal));
        }

        return count;
    }

    [GeneratedRegex(@"\d{4}")]
    private static partial Regex YearRegex();

    [GeneratedRegex(@"^(GIR 0AA|[A-Z]{1,2}\d[A-Z\d]? \d[A-Z]{2})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UkPostcodeRegex();
}
