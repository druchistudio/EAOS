namespace EAOS.SaaSManagement.AdminExperience;

/// <summary>Platform-scope permissions for the Admin Experience catalogue. They are enforced on the server and not by the UI.</summary>
public static class AdminExperiencePermissions
{
    public const string CatalogueRead = "admin-experience.catalogue.read";
    public const string DraftWrite = "admin-experience.draft.write";
    public const string DraftReadAll = "admin-experience.draft.read-all";
    public const string Submit = "admin-experience.submit";
    public const string Validate = "admin-experience.validate";
    public const string Publish = "admin-experience.publish";
    public const string Deprecate = "admin-experience.deprecate";
    public const string Retire = "admin-experience.retire";
    public const string ConfigureDefaults = "admin-experience.defaults.configure";
    public const string ConfigureAvailability = "admin-experience.availability.configure";
    public const string AuditRead = "admin-experience.audit.read";

    public static readonly string[] All =
    [
        CatalogueRead, DraftWrite, DraftReadAll, Submit, Validate, Publish, Deprecate, Retire, ConfigureDefaults, ConfigureAvailability, AuditRead
    ];
}

public static class AdminExperienceRoles
{
    public const string Consumer = "AdminExperienceConsumer";
    public const string Author = "AdminExperienceAuthor";
    public const string Reviewer = "AdminExperienceReviewer";
    public const string Publisher = "AdminExperiencePublisher";
    public const string Administrator = "AdminExperienceAdministrator";
    public const string Auditor = "AdminExperienceAuditor";

    public static readonly IReadOnlyDictionary<string, string[]> Permissions = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        [Consumer] = [AdminExperiencePermissions.CatalogueRead],
        [Author] = [AdminExperiencePermissions.CatalogueRead, AdminExperiencePermissions.DraftWrite, AdminExperiencePermissions.Submit],
        [Reviewer] = [AdminExperiencePermissions.CatalogueRead, AdminExperiencePermissions.DraftReadAll, AdminExperiencePermissions.Validate],
        [Publisher] =
        [
            AdminExperiencePermissions.CatalogueRead, AdminExperiencePermissions.DraftReadAll, AdminExperiencePermissions.Validate,
            AdminExperiencePermissions.Publish, AdminExperiencePermissions.Deprecate, AdminExperiencePermissions.Retire
        ],
        [Administrator] =
        [
            AdminExperiencePermissions.CatalogueRead, AdminExperiencePermissions.DraftWrite, AdminExperiencePermissions.DraftReadAll,
            AdminExperiencePermissions.Submit, AdminExperiencePermissions.Validate, AdminExperiencePermissions.Publish,
            AdminExperiencePermissions.Deprecate, AdminExperiencePermissions.Retire, AdminExperiencePermissions.ConfigureDefaults,
            AdminExperiencePermissions.ConfigureAvailability, AdminExperiencePermissions.AuditRead
        ],
        [Auditor] = [AdminExperiencePermissions.CatalogueRead, AdminExperiencePermissions.AuditRead]
    };
}

public sealed record AdminExperienceActor(string ActorId, string OwnerId, IReadOnlySet<string> Permissions)
{
    public bool Has(string permission) => Permissions.Contains(permission);
}

public interface IAdminExperienceAuthorizer
{
    /// <summary>Resolves the caller. Returns null when unauthenticated.</summary>
    AdminExperienceActor? Resolve(string? actorId, string? ownerId);
}

/// <summary>Role-to-actor map loaded from configuration (`AdminExperience:Actors`). Unknown actors have no access.</summary>
public sealed class ConfiguredAdminExperienceAuthorizer(IReadOnlyDictionary<string, string[]> actorRoles) : IAdminExperienceAuthorizer
{
    public AdminExperienceActor? Resolve(string? actorId, string? ownerId)
    {
        if (string.IsNullOrWhiteSpace(actorId) || string.IsNullOrWhiteSpace(ownerId)) return null;
        var permissions = new HashSet<string>(StringComparer.Ordinal);
        if (actorRoles.TryGetValue(actorId, out var roles))
        {
            foreach (var role in roles)
            {
                if (AdminExperienceRoles.Permissions.TryGetValue(role, out var granted))
                    foreach (var permission in granted) permissions.Add(permission);
            }
        }
        return new AdminExperienceActor(actorId, ownerId, permissions);
    }
}
