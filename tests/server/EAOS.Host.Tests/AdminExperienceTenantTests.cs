using System.Text.Json;
using EAOS.AppConfiguration.UnitTests;
using EAOS.Host.PlatformFoundation;
using EAOS.SaaSManagement.AdminExperience;

namespace EAOS.Host.Tests;

/// <summary>
/// Tenant Admin Experience against real per-instance SQL databases. The platform catalogue is an in-memory catalogue that uses the real service.
/// </summary>
public sealed class AdminExperienceTenantTests
{
    private const string Template = AdminExperienceAssetTypes.Template;
    private const string Theme = AdminExperienceAssetTypes.Theme;
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task Tenant_choices_persist_in_the_instance_database_with_etags_and_stay_isolated()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-admin-experience-" + Guid.NewGuid().ToString("N"));
        var options = new TenantDatabaseOptions { NamePrefix = IntegrationTestDatabases.NewPrefix() };
        var service = new OnboardingService(directory, options);
        try
        {
            var catalogue = new AdminExperienceHarness();
            var classic = await catalogue.PublishNewAsync(Template, "finance-classic", AdminExperienceFixtures.Template());
            var compact = await catalogue.PublishNewAsync(Template, "finance-compact", AdminExperienceFixtures.Template("compact-sidebar"));
            var harbor = await catalogue.PublishNewAsync(Theme, "harbor", AdminExperienceFixtures.Theme());
            foreach (var application in new[] { "commerce", "academy" })
            {
                var policy = await catalogue.SetPolicyAsync(application, new PolicyRequest(
                    new AdminAssetRef("finance-classic", classic), new AdminAssetRef("harbor", harbor),
                    [new AdminAssetRef("finance-compact", null)], [], [], true, true, false, false));
                Assert.True(policy.Ok, policy.Detail);
            }
            service.UseAdminExperienceCatalogue(new InProcessAdminExperienceCatalogueSource(catalogue.Service, catalogue.Consumer));

            var tenant = service.RegisterTenant("Experience " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@example.com", "+919800000011");
            var commerce = Provision(service, tenant.Id, "commerce", "commerce-silver");
            var academy = Provision(service, tenant.Id, "academy", "academy-basic");

            // Nothing is saved: the tenant follows the application default.
            var initial = await service.AdminExperienceState(commerce, "commerce", null, Ct);
            Assert.True(initial.Ok, initial.Detail);
            Assert.Null(initial.ETag);
            var initialEffective = initial.Body!.Value.GetProperty("effective");
            Assert.Equal("application-default", initialEffective.GetProperty("template").GetProperty("source").GetString());
            Assert.Equal("classic-sidebar", initialEffective.GetProperty("layoutTemplateId").GetString());

            // Typography belongs to the canonical system. A tenant cannot set it.
            var typography = await service.SaveAdminExperience(commerce, "commerce", null, Selection(null, AdminExperienceFixtures.Json("{\"fontSize\":20}")), null, Ct);
            Assert.Equal(422, typography.Status);
            Assert.Contains(typography.Errors, error => error.Code == "TYPOGRAPHY_PROPERTY_FORBIDDEN");
            var scale = await service.SaveAdminExperience(commerce, "commerce", null, Selection(null, AdminExperienceFixtures.Json("{\"typographyScale\":3.5}")), null, Ct);
            Assert.Equal(422, scale.Status);

            // A valid choice is saved in the instance database.
            var saved = await service.SaveAdminExperience(commerce, "commerce", null,
                Selection(new AdminAssetRef("finance-compact", compact), AdminExperienceFixtures.Json("{\"typographyScale\":1.2,\"density\":\"compact\"}")), null, Ct);
            Assert.True(saved.Ok, saved.Detail + string.Join(';', saved.Errors.Select(item => item.Message)));
            Assert.NotNull(saved.ETag);
            var effective = saved.Body!.Value.GetProperty("effective");
            Assert.Equal("tenant", effective.GetProperty("template").GetProperty("source").GetString());
            Assert.Equal("compact-sidebar", effective.GetProperty("layoutTemplateId").GetString());
            Assert.Equal(1.2, effective.GetProperty("themeOverrides").GetProperty("typographyScale").GetDouble());

            // Another write needs the current ETag.
            var missing = await service.SaveAdminExperience(commerce, "commerce", null, Selection(null, AdminExperienceFixtures.Json("{\"typographyScale\":1.5}")), null, Ct);
            Assert.Equal(428, missing.Status);
            var stale = await service.SaveAdminExperience(commerce, "commerce", "\"" + Convert.ToBase64String(new byte[32]) + "\"", Selection(null, AdminExperienceFixtures.Json("{\"typographyScale\":1.5}")), null, Ct);
            Assert.Equal(412, stale.Status);
            var updated = await service.SaveAdminExperience(commerce, "commerce", saved.ETag, Selection(new AdminAssetRef("finance-compact", compact), AdminExperienceFixtures.Json("{\"typographyScale\":1.5}")), null, Ct);
            Assert.True(updated.Ok, updated.Detail);
            Assert.NotEqual(saved.ETag, updated.ETag);
            var replay = await service.SaveAdminExperience(commerce, "commerce", saved.ETag, Selection(null, AdminExperienceFixtures.Json("{\"typographyScale\":2.0}")), null, Ct);
            Assert.Equal(412, replay.Status);

            // The row is persisted and survives a host restart.
            var restarted = new OnboardingService(directory, options);
            restarted.UseAdminExperienceCatalogue(new InProcessAdminExperienceCatalogueSource(catalogue.Service, catalogue.Consumer));
            var afterRestart = await restarted.AdminExperienceState(commerce, "commerce", null, Ct);
            Assert.Equal(updated.ETag, afterRestart.ETag);
            Assert.Equal(1.5, afterRestart.Body!.Value.GetProperty("effective").GetProperty("themeOverrides").GetProperty("typographyScale").GetDouble());

            // The other application instance of the same tenant keeps its own database and its own default.
            var other = await service.AdminExperienceState(academy, "academy", null, Ct);
            Assert.True(other.Ok, other.Detail);
            Assert.Null(other.ETag);
            Assert.Equal("classic-sidebar", other.Body!.Value.GetProperty("effective").GetProperty("layoutTemplateId").GetString());
            Assert.Equal(JsonValueKind.Null, other.Body!.Value.GetProperty("effective").GetProperty("themeOverrides").ValueKind);

            // An instance cannot be read through another application's code.
            Assert.Throws<OnboardingException>(() => service.AdminExperienceState(commerce, "academy", null, Ct).GetAwaiter().GetResult());

            // A person who is not a member of the instance has no access.
            var stranger = new AccessActor("stranger", true);
            var denied = Assert.Throws<OnboardingException>(() => service.AdminExperienceState(commerce, "commerce", stranger, Ct).GetAwaiter().GetResult());
            Assert.True(denied.Status is 403 or 404);
            var deniedWrite = Assert.Throws<OnboardingException>(() => service.SaveAdminExperience(commerce, "commerce", updated.ETag, Selection(null, null), stranger, Ct).GetAwaiter().GetResult());
            Assert.True(deniedWrite.Status is 403 or 404);

            // Restoring removes the row and the application default applies again.
            Assert.Equal(428, (await service.RestoreAdminExperience(commerce, "commerce", null, null, Ct)).Status);
            var restored = await service.RestoreAdminExperience(commerce, "commerce", updated.ETag, null, Ct);
            Assert.True(restored.Ok, restored.Detail);
            Assert.Null((await service.AdminExperienceState(commerce, "commerce", null, Ct)).ETag);
        }
        finally
        {
            new TenantSqlDatabase(options).DropIntegrationDatabases(options.NamePrefix);
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task Publication_never_moves_a_tenant_and_upgrade_is_the_tenants_own_decision()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-admin-experience-" + Guid.NewGuid().ToString("N"));
        var options = new TenantDatabaseOptions { NamePrefix = IntegrationTestDatabases.NewPrefix() };
        var service = new OnboardingService(directory, options);
        try
        {
            var catalogue = new AdminExperienceHarness();
            var classic = await catalogue.PublishNewAsync(Template, "finance-classic", AdminExperienceFixtures.Template());
            var harbor = await catalogue.PublishNewAsync(Theme, "harbor", AdminExperienceFixtures.Theme());
            var policy = await catalogue.SetPolicyAsync("commerce", new PolicyRequest(new AdminAssetRef("finance-classic", classic), new AdminAssetRef("harbor", harbor), [new AdminAssetRef("finance-classic", null)], [], [], true, true, false, false));
            Assert.True(policy.Ok, policy.Detail);
            service.UseAdminExperienceCatalogue(new InProcessAdminExperienceCatalogueSource(catalogue.Service, catalogue.Consumer));

            var tenant = service.RegisterTenant("Upgrade " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@example.com", "+919800000012");
            var commerce = Provision(service, tenant.Id, "commerce", "commerce-silver");
            var pinned = await service.SaveAdminExperience(commerce, "commerce", null, new TenantSelectionRequest(new AdminAssetRef("finance-classic", classic), null, null, null, null), null, Ct);
            Assert.True(pinned.Ok, pinned.Detail + string.Join(';', pinned.Errors.Select(item => item.Message)));

            // The platform publishes a new version. The tenant stays where it is.
            var draft = await catalogue.NewVersionAsync(Template, "finance-classic", "minor");
            var classic2 = await catalogue.AdvanceAsync(Template, "finance-classic", draft);
            var stillPinned = await service.AdminExperienceState(commerce, "commerce", null, Ct);
            Assert.Equal(classic, stillPinned.Body!.Value.GetProperty("effective").GetProperty("template").GetProperty("versionId").GetGuid());
            Assert.Equal(pinned.ETag, stillPinned.ETag);
            Assert.Contains(stillPinned.Body!.Value.GetProperty("upgrades").EnumerateArray(), item => item.GetProperty("targetVersionId").GetGuid() == classic2);

            var preview = await service.PreviewAdminExperienceUpgrade(commerce, "commerce", new TenantUpgradeRequest(Template, classic2, false), null, Ct);
            Assert.True(preview.Ok, preview.Detail);
            Assert.Equal(pinned.ETag, (await service.AdminExperienceState(commerce, "commerce", null, Ct)).ETag);

            var applied = await service.ApplyAdminExperienceUpgrade(commerce, "commerce", pinned.ETag, new TenantUpgradeRequest(Template, classic2, false), null, Ct);
            Assert.True(applied.Ok, applied.Detail);
            Assert.Equal(classic2, applied.Body!.Value.GetProperty("effective").GetProperty("template").GetProperty("versionId").GetGuid());
        }
        finally
        {
            new TenantSqlDatabase(options).DropIntegrationDatabases(options.NamePrefix);
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    /// <summary>Owner decision D-03. A tenant with no selection follows the application default. A saved selection stays pinned.</summary>
    [Fact]
    public async Task Tenants_without_a_selection_follow_the_application_default_and_pinned_tenants_do_not_move()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-admin-experience-" + Guid.NewGuid().ToString("N"));
        var options = new TenantDatabaseOptions { NamePrefix = IntegrationTestDatabases.NewPrefix() };
        var service = new OnboardingService(directory, options);
        try
        {
            var catalogue = new AdminExperienceHarness();
            var classic = await catalogue.PublishNewAsync(Template, "finance-classic", AdminExperienceFixtures.Template());
            var compact = await catalogue.PublishNewAsync(Template, "finance-compact", AdminExperienceFixtures.Template("compact-sidebar"));
            var harbor = await catalogue.PublishNewAsync(Theme, "harbor", AdminExperienceFixtures.Theme());
            PolicyRequest Policy(Guid defaultTemplate, string key) => new(new AdminAssetRef(key, defaultTemplate), new AdminAssetRef("harbor", harbor),
                [new AdminAssetRef("finance-classic", null), new AdminAssetRef("finance-compact", null)], [], [], true, true, false, false);
            Assert.True((await catalogue.SetPolicyAsync("commerce", Policy(classic, "finance-classic"))).Ok);
            service.UseAdminExperienceCatalogue(new InProcessAdminExperienceCatalogueSource(catalogue.Service, catalogue.Consumer));

            var tenantA = service.RegisterTenant("Follower " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@example.com", "+919800000015");
            var tenantB = service.RegisterTenant("Pinned " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@example.com", "+919800000016");
            var follower = Provision(service, tenantA.Id, "commerce", "commerce-silver");
            var pinned = Provision(service, tenantB.Id, "commerce", "commerce-silver");
            var pin = await service.SaveAdminExperience(pinned, "commerce", null, Selection(new AdminAssetRef("finance-classic", classic), null), null, Ct);
            Assert.True(pin.Ok, pin.Detail);

            // The platform moves the application default to another template.
            var token = AdminExperienceFixtures.Token(await catalogue.ReloadPolicyAsync("commerce"));
            Assert.True((await catalogue.SetPolicyAsync("commerce", Policy(compact, "finance-compact"), token)).Ok);

            var followerState = await service.AdminExperienceState(follower, "commerce", null, Ct);
            var followed = followerState.Body!.Value.GetProperty("effective");
            Assert.Null(followerState.ETag);
            Assert.Equal("application-default", followed.GetProperty("template").GetProperty("source").GetString());
            Assert.Equal("compact-sidebar", followed.GetProperty("layoutTemplateId").GetString());

            var pinnedState = await service.AdminExperienceState(pinned, "commerce", null, Ct);
            var stayed = pinnedState.Body!.Value.GetProperty("effective");
            Assert.Equal(pin.ETag, pinnedState.ETag);
            Assert.Equal("tenant", stayed.GetProperty("template").GetProperty("source").GetString());
            Assert.Equal("classic-sidebar", stayed.GetProperty("layoutTemplateId").GetString());
            Assert.Equal(classic, stayed.GetProperty("template").GetProperty("versionId").GetGuid());

            // The pinned tenant moves only through its own explicit upgrade, which needs the current ETag.
            var next = await catalogue.AdvanceAsync(Template, "finance-classic", await catalogue.NewVersionAsync(Template, "finance-classic", "minor"));
            var upgrade = new TenantUpgradeRequest(Template, next, false);
            Assert.Equal(428, (await service.ApplyAdminExperienceUpgrade(pinned, "commerce", null, upgrade, null, Ct)).Status);
            Assert.Equal(classic, (await service.AdminExperienceState(pinned, "commerce", null, Ct)).Body!.Value.GetProperty("effective").GetProperty("template").GetProperty("versionId").GetGuid());
            Assert.True((await service.ApplyAdminExperienceUpgrade(pinned, "commerce", pin.ETag, upgrade, null, Ct)).Ok);
            Assert.Equal(next, (await service.AdminExperienceState(pinned, "commerce", null, Ct)).Body!.Value.GetProperty("effective").GetProperty("template").GetProperty("versionId").GetGuid());
        }
        finally
        {
            new TenantSqlDatabase(options).DropIntegrationDatabases(options.NamePrefix);
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    /// <summary>Owner decision D-02. Tenant writes need `admin-experience.customize`. Role management does not imply it.</summary>
    [Fact]
    public async Task Tenant_writes_need_the_customize_permission_and_role_management_does_not_imply_it()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-admin-experience-" + Guid.NewGuid().ToString("N"));
        var options = new TenantDatabaseOptions { NamePrefix = IntegrationTestDatabases.NewPrefix() };
        var service = new OnboardingService(directory, options);
        try
        {
            Assert.Contains("admin-experience.customize", PermissionCatalogue.Ids);
            Assert.Contains("access.role.manage", PermissionCatalogue.Ids);

            var catalogue = new AdminExperienceHarness();
            var classic = await catalogue.PublishNewAsync(Template, "finance-classic", AdminExperienceFixtures.Template());
            var compact = await catalogue.PublishNewAsync(Template, "finance-compact", AdminExperienceFixtures.Template("compact-sidebar"));
            var harbor = await catalogue.PublishNewAsync(Theme, "harbor", AdminExperienceFixtures.Theme());
            var policy = await catalogue.SetPolicyAsync("commerce", new PolicyRequest(
                new AdminAssetRef("finance-classic", classic), new AdminAssetRef("harbor", harbor),
                [new AdminAssetRef("finance-compact", null)], [], [], true, true, false, false));
            Assert.True(policy.Ok, policy.Detail);
            service.UseAdminExperienceCatalogue(new InProcessAdminExperienceCatalogueSource(catalogue.Service, catalogue.Consumer));

            var tenant = service.RegisterTenant("Permission " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@example.com", "+919800000014");
            var commerce = Provision(service, tenant.Id, "commerce", "commerce-silver");
            service.AssignAccess("viewer", commerce, ["product.read"]);
            service.AssignAccess("role-manager", commerce, ["access.role.manage", "access.role.read", "product.read"]);
            service.AssignAccess("customizer", commerce, ["admin-experience.customize", "product.read"]);
            service.AssignAccess("blocked", commerce, ["admin-experience.customize", "product.read"], denials: ["admin-experience.customize"]);
            var viewer = new AccessActor("viewer", true);
            var roleManager = new AccessActor("role-manager", true);
            var customizer = new AccessActor("customizer", true);
            var blocked = new AccessActor("blocked", true);
            var request = Selection(new AdminAssetRef("finance-compact", compact), null);

            // Reading the effective result needs no customization permission.
            Assert.True((await service.AdminExperienceState(commerce, "commerce", null, Ct)).Ok);
            Assert.True((await service.AdminExperienceState(commerce, "commerce", viewer, Ct)).Ok);

            // Without the permission every write is refused, including for a person who manages roles.
            foreach (var actor in new[] { viewer, roleManager, blocked })
            {
                var save = Assert.Throws<OnboardingException>(() => service.SaveAdminExperience(commerce, "commerce", null, request, actor, Ct).GetAwaiter().GetResult());
                Assert.Equal(403, save.Status);
                var restore = Assert.Throws<OnboardingException>(() => service.RestoreAdminExperience(commerce, "commerce", "\"x\"", actor, Ct).GetAwaiter().GetResult());
                Assert.Equal(403, restore.Status);
                var preview = Assert.Throws<OnboardingException>(() => service.ApplyAdminExperienceUpgrade(commerce, "commerce", "\"x\"", new TenantUpgradeRequest(Template, compact, false), actor, Ct).GetAwaiter().GetResult());
                Assert.Equal(403, preview.Status);
            }
            Assert.Null((await service.AdminExperienceState(commerce, "commerce", null, Ct)).ETag);

            // With the permission the write succeeds, and the permission applies to restore as well.
            var saved = await service.SaveAdminExperience(commerce, "commerce", null, request, customizer, Ct);
            Assert.True(saved.Ok, saved.Detail + string.Join(';', saved.Errors.Select(item => item.Message)));
            Assert.Equal(403, Assert.Throws<OnboardingException>(() => service.RestoreAdminExperience(commerce, "commerce", saved.ETag, roleManager, Ct).GetAwaiter().GetResult()).Status);
            Assert.True((await service.RestoreAdminExperience(commerce, "commerce", saved.ETag, customizer, Ct)).Ok);

            // The development operator holds every catalogue permission, so development stays usable.
            var operatorSave = await service.SaveAdminExperience(commerce, "commerce", null, request, new AccessActor(AuthorizationContract.DevelopmentUserId, true), Ct);
            Assert.True(operatorSave.Ok, operatorSave.Detail);
        }
        finally
        {
            new TenantSqlDatabase(options).DropIntegrationDatabases(options.NamePrefix);
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task Missing_platform_catalogue_reports_unavailable_and_changes_nothing()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-admin-experience-" + Guid.NewGuid().ToString("N"));
        var options = new TenantDatabaseOptions { NamePrefix = IntegrationTestDatabases.NewPrefix() };
        var service = new OnboardingService(directory, options);
        try
        {
            service.UseAdminExperienceCatalogue(new UnavailableCatalogue());
            var tenant = service.RegisterTenant("Offline " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@example.com", "+919800000013");
            var commerce = Provision(service, tenant.Id, "commerce", "commerce-silver");
            var state = await service.AdminExperienceState(commerce, "commerce", null, Ct);
            Assert.Equal(503, state.Status);
            Assert.Equal("CATALOGUE_UNAVAILABLE", state.Code);
            var save = await service.SaveAdminExperience(commerce, "commerce", null, Selection(null, AdminExperienceFixtures.Json("{\"typographyScale\":1.2}")), null, Ct);
            Assert.False(save.Ok);
        }
        finally
        {
            new TenantSqlDatabase(options).DropIntegrationDatabases(options.NamePrefix);
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    /// <summary>Owner decision D-10. Tenant selection stays in the tenant AppConfiguration table under one key.</summary>
    [Fact]
    public void Tenant_selection_stays_in_the_tenant_configuration_under_one_key()
    {
        Assert.Equal("admin.experience.selection", TenantAdminExperienceService.ConfigurationKey);
        Assert.Equal(TenantAdminExperienceService.ConfigurationKey, TenantSqlDatabase.AdminExperienceConfigurationKey);
    }

    private static TenantSelectionRequest Selection(AdminAssetRef? template, JsonElement? themeOverrides) => new(template, null, null, themeOverrides, null);

    private sealed class UnavailableCatalogue : IAdminExperienceCatalogueSource
    {
        public Task<AdminApplicationCatalogue?> GetApplicationAsync(string applicationCode, string tenantId, CancellationToken cancellationToken) => Task.FromResult<AdminApplicationCatalogue?>(null);
        public Task<AdminAssetVersionView?> GetVersionAsync(string applicationCode, string tenantId, string assetType, string assetKey, Guid versionId, CancellationToken cancellationToken) => Task.FromResult<AdminAssetVersionView?>(null);
    }

    private static string Provision(OnboardingService service, string tenantId, string applicationCode, string planId)
    {
        var quote = service.Quote(new QuoteRequest { TenantId = tenantId, ApplicationCode = applicationCode, PlanId = planId, SelectedPluginIds = [] });
        var payment = service.Pay(quote.CheckoutId, new PayRequest { TenantId = tenantId, MethodId = "cash", PaymentDate = "2026-12-01", Amount = quote.AmountDue });
        return service.VerifyPayment(payment.PaymentId, "eaos-admin", "Receipt matches the server invoice.").InstanceId
            ?? throw new InvalidOperationException("Provisioning did not return an instance.");
    }
}
