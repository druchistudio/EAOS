using System.Security.Cryptography;
using System.Text;

namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService
{
    public const string DiscoveryMessage = "If this contact is registered, a verification code has been sent.";
    public const string InvalidCodeMessage = "The verification code is not valid or has expired.";

    public DiscoveryAck BeginDiscovery(string? contact, string? clientId)
    {
        var key = ContactAddress.Key(contact);
        var registeredClient = (clientId ?? "").Trim();
        InstalledClients.Require(registeredClient);
        lock (_gate)
        {
            var access = LoadAccess();
            var now = _utcNow();
            var rate = RateFor(access, key);
            Prune(rate, now);
            if (rate.Starts.Count >= 5)
                throw new OnboardingException(429, "attempt-limit", "Too many attempts. Try again later.");
            rate.Starts.Add(now.ToString("O"));
            foreach (var previous in access.Challenges.Where(item => item.ContactKey == key && !item.Consumed))
                previous.Consumed = true;
            var user = FindUser(access, key);
            if (user is not null)
            {
                var challengeId = "otp-" + Guid.NewGuid().ToString("N")[..12];
                var code = RandomNumberGenerator.GetInt32(0, 1000000).ToString("D6");
                access.Challenges.Add(new DiscoveryChallenge
                {
                    Id = challengeId,
                    ContactKey = key,
                    UserId = user.Id,
                    CodeHash = Hash(challengeId + ":" + code),
                    ExpiresAt = now.AddMinutes(5).ToString("O"),
                    ClientId = registeredClient
                });
                if (_authorization.DevelopmentIdentity)
                    _developmentOtps[key] = code;
            }
            else if (_authorization.DevelopmentIdentity)
                _developmentOtps.Remove(key);

            SaveAccess(access);
        }

        return new DiscoveryAck("verification-sent", DiscoveryMessage);
    }

    public DiscoverySession CompleteDiscovery(string? contact, string? code, string? clientId)
    {
        var key = ContactAddress.Key(contact);
        var registeredClient = (clientId ?? "").Trim();
        InstalledClients.Require(registeredClient);
        var submitted = (code ?? "").Trim();
        lock (_gate)
        {
            var access = LoadAccess();
            var now = _utcNow();
            var rate = RateFor(access, key);
            Prune(rate, now);
            if (rate.Failures.Count >= 5)
                throw new OnboardingException(429, "attempt-limit", "Too many attempts. Try again later.");
            var challenge = access.Challenges.LastOrDefault(item => item.ContactKey == key && !item.Consumed && item.ClientId == registeredClient);
            var unexpired = challenge is not null && DateTimeOffset.TryParse(challenge.ExpiresAt, out var expires) && expires >= now;
            var matches = unexpired && challenge!.Attempts < 5 && submitted.Length == 6 && Hash(challenge.Id + ":" + submitted) == challenge.CodeHash;
            if (!matches || challenge is null)
            {
                if (challenge is not null)
                    challenge.Attempts++;
                rate.Failures.Add(now.ToString("O"));
                SaveAccess(access);
                throw new OnboardingException(401, "invalid-code", InvalidCodeMessage);
            }

            challenge.Consumed = true;
            var user = access.Users.SingleOrDefault(item => item.Id == challenge.UserId)
                ?? throw new OnboardingException(401, "invalid-code", InvalidCodeMessage);
            var token = NewToken();
            var sessionExpiry = now.AddHours(12);
            access.Sessions.Add(new StoredSession
            {
                Id = "session-" + Guid.NewGuid().ToString("N")[..12],
                UserId = user.Id,
                Issuer = user.Issuer,
                Subject = user.Subject,
                TokenId = Hash(token),
                ExpiresAt = sessionExpiry.ToString("O")
            });
            SaveAccess(access);
            if (_authorization.DevelopmentIdentity)
                _developmentOtps.Remove(key);
            return new DiscoverySession(token, sessionExpiry.ToString("O"));
        }
    }

    public AuthenticatedIdentity? ValidateDiscoverySession(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;
        var hash = Hash(token);
        lock (_gate)
        {
            var access = LoadAccess();
            var session = access.Sessions.FirstOrDefault(item => item.TokenId == hash && !item.Ended);
            if (session is null || !DateTimeOffset.TryParse(session.ExpiresAt, out var expires) || expires < _utcNow())
                return null;
            return new AuthenticatedIdentity("eaos-identity", session.Issuer, session.Subject, "eaos", _utcNow(), expires, "otp", hash, new Dictionary<string, string>());
        }
    }

    public WorkspaceDiscoveryView DiscoverWorkspaces(AccessActor? actor, string? clientId)
    {
        var user = RequireVerified(actor);
        var application = InstalledClients.Require(clientId);
        return ListWorkspaces(user, application);
    }

    public OpenedWorkspaceView OpenWorkspace(AccessActor? actor, string? clientId, string? instanceId)
    {
        var user = RequireVerified(actor);
        var application = InstalledClients.Require(clientId);
        if (string.IsNullOrWhiteSpace(instanceId))
            throw new OnboardingException(400, "invalid-instance", "Choose a workspace.");
        return AuthorizeWorkspace(user, application, instanceId.Trim());
    }

    public OpenedWorkspaceView OpenWeb(AccessActor? actor, string? requestHost, int? requestPort, string? forwardedHost, string? remoteIp)
    {
        var user = RequireVerified(actor);
        var resolved = ResolveRequest(ComposeHost(requestHost, requestPort), forwardedHost, remoteIp);
        if (resolved.Kind != "instance" || string.IsNullOrWhiteSpace(resolved.InstanceId) || string.IsNullOrWhiteSpace(resolved.ApplicationCode))
            throw new OnboardingException(409, "product-root", "This address opens the product site.");
        return AuthorizeWorkspace(user, resolved.ApplicationCode, resolved.InstanceId);
    }

    internal string? ReadDevelopmentOtp(string contact)
    {
        if (!_authorization.DevelopmentIdentity)
            return null;
        var key = ContactAddress.Key(contact);
        return _developmentOtps.TryGetValue(key, out var code) ? code : null;
    }

    internal string GrantVerifiedAccess(string instanceId, string displayName, string? email, string? mobile, string membershipStatus = "Active")
    {
        if (membershipStatus is not ("Active" or "Invited" or "Suspended" or "Revoked"))
            throw new OnboardingException(400, "invalid-membership", "The membership status is not valid.");
        var emailValue = string.IsNullOrWhiteSpace(email) ? null : ContactAddress.Email(email);
        var mobileValue = string.IsNullOrWhiteSpace(mobile) ? null : ContactAddress.Mobile(mobile);
        if (emailValue is null && mobileValue is null)
            throw new OnboardingException(400, "invalid-contact", "A verified email address or mobile number is required.");
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = state.Instances.SingleOrDefault(item => item.Id == instanceId)
                ?? throw new OnboardingException(404, "instance-not-found", "This application instance has not been provisioned.");
            var access = LoadAccess();
            var user = access.Users.FirstOrDefault(item =>
                (emailValue is not null && item.EmailNormalized == emailValue)
                || (mobileValue is not null && item.MobileNormalized == mobileValue));
            var now = _utcNow().ToString("O");
            if (user is null)
            {
                user = new AccessUser
                {
                    Id = "user-" + Guid.NewGuid().ToString("N")[..12],
                    DisplayName = string.IsNullOrWhiteSpace(displayName) ? "User" : displayName.Trim(),
                    Issuer = "eaos-identity",
                    EmailNormalized = emailValue,
                    MobileNormalized = mobileValue
                };
                user.Subject = user.Id;
                access.Users.Add(user);
            }
            else
            {
                user.EmailNormalized ??= emailValue;
                user.MobileNormalized ??= mobileValue;
            }

            if (access.Memberships.Any(item => item.UserId == user.Id && item.InstanceId == instance.Id))
                throw new OnboardingException(409, "membership-exists", "This user already has a membership for the application instance.");
            access.Memberships.Add(new AccessMembership
            {
                Id = "membership-" + Guid.NewGuid().ToString("N")[..12],
                Issuer = user.Issuer,
                Subject = user.Subject,
                UserId = user.Id,
                TenantId = instance.TenantId,
                ApplicationProductId = instance.ApplicationCode,
                ApplicationCode = instance.ApplicationCode,
                InstanceId = instance.Id,
                Status = membershipStatus,
                Revision = 1,
                CreatedAt = now,
                UpdatedAt = now,
                ActivatedAt = membershipStatus == "Active" ? now : null
            });
            SaveAccess(access);
            return user.Id;
        }
    }

    internal static string WorkspaceAvailability(string? tenantStatus, string? instanceStatus, string? provisioningState, bool subscriptionActive)
    {
        if (string.Equals(tenantStatus, "suspended", StringComparison.OrdinalIgnoreCase) || string.Equals(instanceStatus, "suspended", StringComparison.OrdinalIgnoreCase))
            return "suspended";
        if (string.Equals(provisioningState, "RecoveryRequired", StringComparison.Ordinal))
            return "recovery-required";
        if (!string.Equals(instanceStatus, "ready", StringComparison.OrdinalIgnoreCase) || !string.Equals(provisioningState, "Completed", StringComparison.Ordinal))
            return "provisioning";
        if (!subscriptionActive)
            return "subscription-restricted";
        return "available";
    }

    private WorkspaceDiscoveryView ListWorkspaces(AccessActor user, string application)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var access = LoadAccess();
            var rows = new List<(string TenantId, WorkspaceInstanceView View)>();
            foreach (var membership in access.Memberships.Where(item => item.UserId == user.UserId && item.ApplicationCode == application))
            {
                if (!string.Equals(CurrentStatus(membership), "Active", StringComparison.Ordinal))
                    continue;
                var instance = state.Instances.SingleOrDefault(item => item.Id == membership.InstanceId && item.ApplicationCode == application);
                if (instance is null || instance.TenantId != membership.TenantId)
                    continue;
                var tenant = state.Tenants.SingleOrDefault(item => item.Id == instance.TenantId);
                if (tenant is null)
                    continue;
                rows.Add((tenant.Id, ToWorkspace(state, tenant, instance)));
            }

            var organizations = rows.GroupBy(item => item.TenantId, StringComparer.Ordinal).Select(group =>
                new WorkspaceOrganizationView(group.Key, group.First().View.OrganizationName, group.Select(item => item.View).OrderBy(item => item.DisplayName, StringComparer.Ordinal).ToArray())
            ).OrderBy(item => item.OrganizationName, StringComparer.Ordinal).ToArray();
            var name = PlatformCatalogue.Application(application).Name;
            return new WorkspaceDiscoveryView(application, name, organizations);
        }
    }

    private OpenedWorkspaceView AuthorizeWorkspace(AccessActor user, string application, string instanceId)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var access = LoadAccess();
            var instance = state.Instances.SingleOrDefault(item => item.Id == instanceId);
            if (instance is null)
                throw new OnboardingException(403, "MembershipDenied", "This user has no membership for the application.");
            if (!string.Equals(instance.ApplicationCode, application, StringComparison.Ordinal))
                throw new OnboardingException(403, "application-mismatch", "This workspace belongs to a different application.");
            var membership = access.Memberships.SingleOrDefault(item => item.UserId == user.UserId && item.InstanceId == instance.Id && item.TenantId == instance.TenantId);
            if (membership is null || !string.Equals(CurrentStatus(membership), "Active", StringComparison.Ordinal))
                throw new OnboardingException(403, "MembershipDenied", "This user has no membership for the application.");
            var tenant = state.Tenants.SingleOrDefault(item => item.Id == instance.TenantId)
                ?? throw new OnboardingException(404, "instance-not-found", "This workspace is not available.");
            var view = ToWorkspace(state, tenant, instance);
            if (!view.CanOpen)
                throw new OnboardingException(409, view.Availability, "This workspace cannot be opened.");
            return new OpenedWorkspaceView(view.InstanceId, instance.TenantId, instance.ApplicationCode, view.ApplicationName, view.OrganizationName, view.DisplayName, view.Availability);
        }
    }

    private static WorkspaceInstanceView ToWorkspace(FoundationState state, StoredTenant tenant, StoredInstance instance)
    {
        var checkout = state.Checkouts.SingleOrDefault(item => item.Id == instance.CheckoutId);
        var availability = WorkspaceAvailability(tenant.Status, instance.Status, instance.ProvisioningState, checkout?.Paid == true);
        var host = state.Domains.FirstOrDefault(item => item.InstanceId == instance.Id && item.DomainType == "subdomain")?.Hostname;
        var code = string.IsNullOrWhiteSpace(instance.InstanceCode) ? instance.Id : instance.InstanceCode;
        var display = string.IsNullOrWhiteSpace(host) ? code : host.Split('.')[0];
        var applicationName = PlatformCatalogue.Application(instance.ApplicationCode).Name;
        return new WorkspaceInstanceView(instance.Id, tenant.OrganizationName, display, code, applicationName, availability, availability == "available");
    }

    private static AccessActor RequireVerified(AccessActor? actor)
    {
        if (actor is not { Authenticated: true, TokenValidated: true } || string.IsNullOrWhiteSpace(actor.UserId))
            throw new OnboardingException(401, "Unauthenticated", "Sign in is required.");
        return actor;
    }

    private static AccessUser? FindUser(AccessFile access, string key)
    {
        if (key.StartsWith("email:", StringComparison.Ordinal))
        {
            var email = key["email:".Length..];
            return access.Users.FirstOrDefault(item => item.EmailNormalized == email);
        }

        var mobile = key["mobile:".Length..];
        return access.Users.FirstOrDefault(item => item.MobileNormalized == mobile);
    }

    private static DiscoveryRate RateFor(AccessFile access, string key)
    {
        var rate = access.Rates.FirstOrDefault(item => item.Key == key);
        if (rate is not null)
            return rate;
        rate = new DiscoveryRate { Key = key };
        access.Rates.Add(rate);
        return rate;
    }

    private static void Prune(DiscoveryRate rate, DateTimeOffset now)
    {
        var cutoff = now.AddMinutes(-15);
        rate.Starts.RemoveAll(item => !DateTimeOffset.TryParse(item, out var at) || at < cutoff);
        rate.Failures.RemoveAll(item => !DateTimeOffset.TryParse(item, out var at) || at < cutoff);
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static string NewToken()
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        return raw.TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private sealed class DiscoveryChallenge
    {
        public string Id { get; set; } = "";
        public string ContactKey { get; set; } = "";
        public string UserId { get; set; } = "";
        public string CodeHash { get; set; } = "";
        public string ExpiresAt { get; set; } = "";
        public int Attempts { get; set; }
        public bool Consumed { get; set; }
        public string ClientId { get; set; } = "";
    }

    private sealed class DiscoveryRate
    {
        public string Key { get; set; } = "";
        public List<string> Starts { get; set; } = [];
        public List<string> Failures { get; set; } = [];
    }
}

internal static class InstalledClients
{
    private static readonly Dictionary<string, string> Applications = new(StringComparer.Ordinal)
    {
        ["druchi-commerce-web"] = "commerce",
        ["druchi-commerce-desktop"] = "commerce",
        ["druchi-commerce-mobile"] = "commerce",
        ["druchi-academic-web"] = "academy",
        ["druchi-academic-desktop"] = "academy",
        ["druchi-academic-mobile"] = "academy"
    };

    public static string Require(string? clientId)
    {
        var id = (clientId ?? "").Trim();
        if (!Applications.TryGetValue(id, out var application))
            throw new OnboardingException(400, "unknown-client", "This application client is not registered.");
        return application;
    }
}

internal static class ContactAddress
{
    public static string Key(string? input)
    {
        var value = (input ?? "").Trim();
        if (value.Contains('@'))
            return "email:" + Email(value);
        return "mobile:" + Mobile(value);
    }

    public static string Email(string? input)
    {
        var value = (input ?? "").Trim().ToLowerInvariant();
        if (value.Length is < 6 or > 200 || value.Contains(' ') || !value.Contains('@'))
            throw new OnboardingException(400, "invalid-contact", "Enter a valid email address or mobile number.");
        var parts = value.Split('@');
        if (parts.Length != 2 || parts[0].Length == 0 || !parts[1].Contains('.') || parts[1].StartsWith('.') || parts[1].EndsWith('.'))
            throw new OnboardingException(400, "invalid-contact", "Enter a valid email address or mobile number.");
        return value;
    }

    public static string Mobile(string? input)
    {
        var raw = (input ?? "").Trim();
        var builder = new StringBuilder();
        foreach (var character in raw)
        {
            if (char.IsDigit(character) || character == '+')
                builder.Append(character);
        }

        var value = builder.ToString();
        if (value.StartsWith("00", StringComparison.Ordinal))
            value = "+" + value[2..];
        if (!value.StartsWith("+", StringComparison.Ordinal))
            throw new OnboardingException(400, "invalid-contact", "Enter the mobile number with its country calling code.");
        var digits = value[1..];
        if (digits.Length is < 8 or > 15 || digits[0] == '0' || digits.Any(character => !char.IsDigit(character)))
            throw new OnboardingException(400, "invalid-contact", "Enter a valid email address or mobile number.");
        return "+" + digits;
    }
}
