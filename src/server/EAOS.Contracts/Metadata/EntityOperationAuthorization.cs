namespace EAOS.Contracts.Metadata;

/// <summary>
/// Server-side authorization boundary for entity form operations.
/// Browser-supplied tenant and application identifiers are not authority.
/// Presentation metadata is intentionally not an input.
/// </summary>
public static class EntityOperationAuthorizer
{
    public static EntityOperationAuthorizationResult Authorize(
        TrustedServerContext trusted,
        ClientSuppliedContext? client,
        EntityOperationAuthorizationRequest request,
        IReadOnlySet<string> grantedOperations)
    {
        ArgumentNullException.ThrowIfNull(trusted);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(grantedOperations);

        if (string.IsNullOrWhiteSpace(trusted.TenantId) || string.IsNullOrWhiteSpace(trusted.ApplicationId))
            return Deny("Trusted server context is incomplete.");
        if (!string.IsNullOrEmpty(client?.AccessToken))
            return Deny("A browser-supplied access token is not authorization.");
        if (client?.TenantId is { } tenant && !string.Equals(tenant, trusted.TenantId, StringComparison.Ordinal))
            return Deny("Browser-supplied tenant does not match the trusted context.");
        if (client?.ApplicationId is { } application && !string.Equals(application, trusted.ApplicationId, StringComparison.Ordinal))
            return Deny("Browser-supplied application does not match the trusted context.");
        if (request.Operation != EntityFormOperation.Create && string.IsNullOrWhiteSpace(request.RecordId))
            return Deny("Edit and view require a record id in the trusted tenant.");

        var key = request.EntityId + ":" + request.Operation.ToString().ToLowerInvariant();
        if (!grantedOperations.Contains(key) && !grantedOperations.Contains("*"))
            return Deny("The trusted context does not grant this entity operation.");

        return new EntityOperationAuthorizationResult(true, "allowed", trusted.TenantId, trusted.ApplicationInstanceId);
    }

    public static EntityOperationAuthorizationResult AuthorizeRestore(
        TrustedServerContext trusted,
        ClientSuppliedContext? client,
        EntityOperationAuthorizationRequest request,
        IReadOnlySet<string> grantedOperations) =>
        Authorize(trusted, client, request, grantedOperations);

    public static string DraftStorageKey(string tenantId, string userId, string applicationInstanceId, string formInstanceId) =>
        "draft:" + tenantId + ":" + userId + ":" + applicationInstanceId + ":" + formInstanceId;

    public static bool DraftKeyBelongsToTenant(string draftKey, string tenantId) =>
        draftKey.StartsWith("draft:" + tenantId + ":", StringComparison.Ordinal);

    private static EntityOperationAuthorizationResult Deny(string reason) =>
        new(false, reason, null, null);
}

public sealed record TrustedServerContext(string TenantId, string ApplicationId, string ApplicationInstanceId, string UserId);

public sealed record ClientSuppliedContext(string? TenantId, string? ApplicationId, string? AccessToken);

public sealed record EntityOperationAuthorizationRequest(string EntityId, EntityFormOperation Operation, string? RecordId);

public sealed record EntityOperationAuthorizationResult(bool Allowed, string Reason, string? TenantId, string? ApplicationInstanceId);
