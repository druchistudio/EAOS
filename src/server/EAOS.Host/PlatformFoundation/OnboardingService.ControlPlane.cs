namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService
{
    public HostResolution ResolveRequest(string? requestHost, string? forwardedHost, string? remoteIp)
    {
        var host = requestHost;
        if (!string.IsNullOrWhiteSpace(forwardedHost))
        {
            var remote = NormalizeRemote(remoteIp);
            if (remote is null || !_trustedProxies.Contains(remote))
                host = requestHost;
            else
                host = forwardedHost.Split(',')[0].Trim();
        }

        return ResolveHost(host);
    }

    public PublicHostView DescribeRequest(string? requestHost, int? requestPort, string? forwardedHost, string? remoteIp)
    {
        var resolved = ResolveRequest(ComposeHost(requestHost, requestPort), forwardedHost, remoteIp);
        return new PublicHostView(
            resolved.Kind,
            resolved.ApplicationCode,
            resolved.Kind == "instance" ? resolved.TenantId : null,
            resolved.Kind == "instance" ? resolved.InstanceId : null,
            resolved.Hostname,
            resolved.Kind == "instance" ? "available" : "registration");
    }

    public HostResolution ResolveHost(string? host)
    {
        var port = ProductDomains.ReadPort(host);
        var name = ProductDomains.Normalize(host);
        var root = ProductDomains.ApplicationForRoot(name) ?? PlatformCatalogue.ApplicationForPublicDomain(name);
        if (root is not null)
            return new HostResolution("product-root", root, null, null, null, name);

        var deployment = ProductDomains.DeploymentApplication(port);
        if (deployment is not null && name is "localhost" or "127.0.0.1")
            return new HostResolution("product-root", deployment, null, null, null, name);
        if (deployment is not null && name.EndsWith(".localhost", StringComparison.Ordinal))
        {
            var dot = name.IndexOf('.');
            if (dot > 0 && name.IndexOf('.', dot + 1) < 0)
                name = ProductDomains.Normalize(name[..dot] + "." + ProductDomains.Root(deployment));
        }

        root = ProductDomains.ApplicationForRoot(name) ?? PlatformCatalogue.ApplicationForPublicDomain(name);
        if (root is not null)
            return new HostResolution("product-root", root, null, null, null, name);

        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var matches = state.Domains.Where(item => string.Equals(item.Hostname, name, StringComparison.Ordinal)).ToArray();
            if (matches.Length == 0)
                throw new OnboardingException(404, "unknown-host", "This host is not assigned to an application instance.");
            if (matches.Length > 1)
                throw new OnboardingException(409, "ambiguous-host", "This host maps to more than one application instance.");
            var domain = matches[0];
            if (!string.Equals(domain.VerificationState, "verified", StringComparison.Ordinal))
                throw new OnboardingException(409, "unverified-host", "This host is not verified for application runtime.");
            var instance = state.Instances.SingleOrDefault(item => item.Id == domain.InstanceId)
                ?? throw new OnboardingException(404, "unknown-host", "This host is not assigned to an application instance.");
            if (!string.Equals(instance.ApplicationCode, domain.ApplicationCode, StringComparison.Ordinal))
                throw new OnboardingException(409, "ambiguous-host", "The host mapping does not match the application instance.");
            var tenant = state.Tenants.SingleOrDefault(item => item.Id == instance.TenantId)
                ?? throw new OnboardingException(404, "unknown-host", "This host is not assigned to an application instance.");
            if (string.Equals(tenant.Status, "suspended", StringComparison.Ordinal) || string.Equals(instance.Status, "suspended", StringComparison.Ordinal))
                throw new OnboardingException(409, "suspended-host", "This application instance is suspended.");
            if (instance.Status != "ready" || instance.ProvisioningState != "Completed" || string.IsNullOrWhiteSpace(instance.DatabaseName))
                throw new OnboardingException(409, "instance-not-ready", "This application instance is not ready.");
            return new HostResolution("instance", instance.ApplicationCode, instance.TenantId, instance.Id, instance.DatabaseName, name);
        }
    }

    public string BeginCustomDomain(string? actor, string? permission, string? instanceId, string? hostname)
    {
        return WithManager(actor, permission, state =>
        {
            var instance = FindInstance(state, instanceId);
            var name = ProductDomains.Normalize(hostname);
            if (ProductDomains.ApplicationForRoot(name) is not null)
                throw new OnboardingException(409, "domain-conflict", "A product root domain cannot be assigned to a tenant instance.");
            if (state.Domains.Any(item => string.Equals(item.Hostname, name, StringComparison.Ordinal)))
                throw new OnboardingException(409, "domain-conflict", "That host name is already assigned.");
            var token = "eaos-verify-" + Guid.NewGuid().ToString("N");
            state.Domains.Add(new StoredInstanceDomain
            {
                Hostname = name,
                InstanceId = instance.Id,
                ApplicationCode = instance.ApplicationCode,
                DomainType = "custom",
                VerificationState = "unverified",
                VerificationToken = token
            });
            AuditManagement(state, actor!.Trim(), "domain-challenge", instance.Id, "Custom domain challenge issued for " + name + ".");
            _store.Save(state);
            return token;
        });
    }

    public HostResolution ConfirmCustomDomain(string? actor, string? permission, string? instanceId, string? hostname, string? observedTxt)
    {
        return WithManager(actor, permission, state =>
        {
            var instance = FindInstance(state, instanceId);
            var name = ProductDomains.Normalize(hostname);
            var domain = state.Domains.SingleOrDefault(item => string.Equals(item.Hostname, name, StringComparison.Ordinal) && item.InstanceId == instance.Id)
                ?? throw new OnboardingException(404, "unknown-host", "This custom domain challenge was not found.");
            if (domain.DomainType != "custom" || string.IsNullOrWhiteSpace(domain.VerificationToken))
                throw new OnboardingException(409, "unverified-host", "This host does not have a verification challenge.");
            if (!string.Equals(observedTxt?.Trim(), domain.VerificationToken, StringComparison.Ordinal))
                throw new OnboardingException(409, "unverified-host", "The observed DNS TXT value does not match the verification challenge.");
            domain.VerificationState = "verified";
            AuditManagement(state, actor!.Trim(), "domain-verified", instance.Id, "Custom domain verified for " + name + ".");
            _store.Save(state);
            if (instance.Status != "ready" || string.IsNullOrWhiteSpace(instance.DatabaseName))
                return new HostResolution("instance", instance.ApplicationCode, instance.TenantId, instance.Id, instance.DatabaseName, name);
            return new HostResolution("instance", instance.ApplicationCode, instance.TenantId, instance.Id, instance.DatabaseName, name);
        });
    }

    public string SetDefaultProvisioningMode(string? actor, string? permission, string? mode)
    {
        var normalized = NormalizeMode(mode);
        return WithManager(actor, permission, state =>
        {
            state.DefaultProvisioningMode = normalized;
            AuditManagement(state, actor!.Trim(), "provisioning-default", "platform", "Default provisioning mode is " + normalized + ". Existing instances were not changed.");
            _store.Save(state);
            return normalized;
        });
    }

    public string SetInstanceProvisioningMode(string? actor, string? permission, string? instanceId, string? mode)
    {
        var normalized = NormalizeMode(mode);
        return WithManager(actor, permission, state =>
        {
            var instance = FindInstance(state, instanceId);
            instance.ProvisioningMode = normalized;
            AuditManagement(state, actor!.Trim(), "provisioning-mode", instance.Id, "Instance provisioning mode is " + normalized + ". No database was created, moved, or deleted.");
            _store.Save(state);
            return normalized;
        });
    }

    public string RegisterConnectionProfile(string? actor, string? permission, string? instanceId, string? name, string? secretReference)
    {
        RequireManager(actor, permission);
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(secretReference))
            throw new OnboardingException(400, "invalid-profile", "A connection profile name and secret reference are required.");
        var profileId = _store.RegisterConnectionProfile(name.Trim(), secretReference.Trim());
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = FindInstance(state, instanceId);
            instance.ConnectionProfileId = profileId;
            AuditManagement(state, actor!.Trim(), "connection-profile", instance.Id, "Connection profile " + profileId + " was attached. The secret value was not stored.");
            _store.Save(state);
        }

        return profileId;
    }

    private string RememberDefaultMode(FoundationState state)
    {
        if (state.DefaultProvisioningMode is not ("PreCreatedDatabase" or "AutomaticDatabase"))
            state.DefaultProvisioningMode = _databases.DefaultProvisioningMode is "PreCreatedDatabase" ? "PreCreatedDatabase" : "AutomaticDatabase";
        return state.DefaultProvisioningMode;
    }

    internal static string? ComposeHost(string? requestHost, int? requestPort)
    {
        if (requestPort is > 0 and not (80 or 443) && !string.IsNullOrWhiteSpace(requestHost) && !requestHost.Contains(':'))
            return requestHost + ":" + requestPort.Value;
        return requestHost;
    }

    private static string? NormalizeRemote(string? remoteIp)
    {
        if (string.IsNullOrWhiteSpace(remoteIp))
            return null;
        var value = remoteIp.Trim();
        const string mapped = "::ffff:";
        return value.StartsWith(mapped, StringComparison.OrdinalIgnoreCase) ? value[mapped.Length..] : value;
    }

    private static string NormalizeMode(string? mode)
    {
        var value = (mode ?? "").Trim();
        if (value is not ("PreCreatedDatabase" or "AutomaticDatabase"))
            throw new OnboardingException(400, "invalid-provisioning-mode", "Provisioning mode must be PreCreatedDatabase or AutomaticDatabase.");
        return value;
    }
}
