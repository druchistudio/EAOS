namespace EAOS.DruChi.Studio.Domain;

public sealed record Website
{
    private Website(Guid id, string tenantId, string applicationInstanceId, string name, string primaryHost, DateTimeOffset createdAtUtc)
    {
        Id = id;
        TenantId = tenantId;
        ApplicationInstanceId = applicationInstanceId;
        Name = name;
        PrimaryHost = primaryHost;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; }
    public string TenantId { get; }
    public string ApplicationInstanceId { get; }
    public string Name { get; }
    public string PrimaryHost { get; }
    public DateTimeOffset CreatedAtUtc { get; }

    public static Website Create(
        Guid id,
        string tenantId,
        string applicationInstanceId,
        string name,
        string primaryHost,
        DateTimeOffset createdAtUtc)
    {
        if (id == Guid.Empty) throw new StudioDomainException("website-id-required", "A website identifier is required.");
        tenantId = Required(tenantId, "tenant-required", "A tenant identifier is required.");
        applicationInstanceId = Required(applicationInstanceId, "application-instance-required", "An application instance identifier is required.");
        name = Required(name, "website-name-required", "A website name is required.");
        primaryHost = NormalizeHost(primaryHost);
        if (name.Length > 160) throw new StudioDomainException("website-name-too-long", "Website name cannot exceed 160 characters.");
        return new Website(id, tenantId, applicationInstanceId, name, primaryHost, createdAtUtc.ToUniversalTime());
    }

    private static string Required(string value, string code, string message)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new StudioDomainException(code, message);
        return value.Trim();
    }

    private static string NormalizeHost(string value)
    {
        value = Required(value, "website-host-required", "A primary host is required.").Trim().TrimEnd('.');
        if (value.Length > 253 || value.Contains('/') || value.Contains(' ') || value.Contains(':'))
            throw new StudioDomainException("website-host-invalid", "Primary host must be a hostname without a scheme, port or path.");
        return value.ToLowerInvariant();
    }
}
