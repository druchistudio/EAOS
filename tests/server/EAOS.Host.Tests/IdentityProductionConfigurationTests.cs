using EAOS.Host.PlatformFoundation;
using Microsoft.Extensions.Configuration;

namespace EAOS.Host.Tests;

public sealed class IdentityProductionConfigurationTests
{
    [Fact]
    public void Development_starts_without_undecided_production_values()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IdentityTokens:AccessMinutes"] = "15",
            ["IdentityTokens:RefreshMinutes"] = "480"
        }).Build();
        IdentityProductionConfiguration.Require(true, configuration);
        Assert.False(IdentityLockoutOptions.From(configuration).IsConfigured);
    }

    [Fact]
    public void Development_startup_still_rejects_missing_token_lifetimes()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var error = Assert.Throws<InvalidOperationException>(() => IdentityProductionConfiguration.Require(true, configuration));
        Assert.Contains("IdentityTokens:AccessMinutes", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Production_fails_closed_until_lifetimes_are_configured_and_rejects_named_providers()
    {
        var empty = new ConfigurationBuilder().AddInMemoryCollection().Build();
        Assert.Throws<InvalidOperationException>(() => IdentityProductionConfiguration.Require(false, empty));

        var lifetimes = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IdentityTokens:AccessMinutes"] = "15",
            ["IdentityTokens:RefreshMinutes"] = "60"
        }).Build();
        IdentityProductionConfiguration.Require(false, lifetimes);

        var signingKey = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IdentityTokens:AccessMinutes"] = "15",
            ["IdentityTokens:RefreshMinutes"] = "60",
            ["IdentityTokens:SigningKey"] = "not-a-real-key"
        }).Build();
        Assert.Throws<InvalidOperationException>(() => IdentityProductionConfiguration.Require(false, signingKey));

        var email = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IdentityTokens:AccessMinutes"] = "15",
            ["IdentityTokens:RefreshMinutes"] = "60",
            ["IdentityDelivery:EmailProvider"] = "unapproved"
        }).Build();
        Assert.Throws<InvalidOperationException>(() => IdentityProductionConfiguration.Require(false, email));
    }

    [Fact]
    public void Lockout_configuration_rejects_a_partial_pair()
    {
        var partial = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IdentityLockout:FailedAttemptLimit"] = "5"
        }).Build();
        Assert.Throws<InvalidOperationException>(() => IdentityLockoutOptions.From(partial));

        var invalid = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IdentityLockout:FailedAttemptLimit"] = "0",
            ["IdentityLockout:DurationMinutes"] = "15"
        }).Build();
        Assert.Throws<InvalidOperationException>(() => IdentityLockoutOptions.From(invalid));
    }

    [Fact]
    public void Identity_user_metadata_is_not_registered_through_plugin_entities()
    {
        var entities = RuntimeMetadataCatalogue.Contributions.SelectMany(contribution => contribution.Entities).ToArray();
        Assert.DoesNotContain(entities, entity => entity.Id.Contains("identity", StringComparison.OrdinalIgnoreCase));
        var fieldIds = entities.SelectMany(entity => entity.Fields).Select(field => field.Id);
        Assert.DoesNotContain(fieldIds, id =>
            id.Contains("PasswordHash", StringComparison.OrdinalIgnoreCase)
            || id.Contains("SecurityStamp", StringComparison.OrdinalIgnoreCase)
            || id.Contains("Recovery", StringComparison.OrdinalIgnoreCase));
    }
}
