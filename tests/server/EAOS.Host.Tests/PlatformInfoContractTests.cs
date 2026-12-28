using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class PlatformInfoContractTests
{
    [Fact]
    public void Default_host_identity_preserves_legacy_platform_and_product_values()
    {
        var options = new PlatformHostOptions();

        var identity = options.ToContract();

        Assert.Equal("eaos", identity.PlatformId);
        Assert.Equal("EAOS", identity.PlatformName);
        Assert.Equal("druchi-studio", identity.ProductId);
        Assert.Equal("DruChi Studio", identity.ProductName);
    }

    [Fact]
    public void Platform_info_contract_exposes_capability_state_without_removing_legacy_fields()
    {
        var contract = PlatformInfoContractFactory.Create(new PlatformHostOptions());

        Assert.Equal("eaos", contract.Identity.PlatformId);
        var capability = Assert.Single(contract.Capabilities);
        Assert.Equal("tenant-configuration-persistence", capability.Id);
        Assert.Equal("disabled", capability.Status);
        Assert.Contains("trusted tenant context", capability.Reason);
    }

    [Fact]
    public void Host_identity_can_be_configured_without_changing_contract_shape()
    {
        var options = new PlatformHostOptions
        {
            PlatformId = "eaos",
            PlatformName = "EAOS Platform",
            ProductId = "commerce",
            ProductName = "DruChi Commerce"
        };

        var identity = options.ToContract();

        Assert.Equal("commerce", identity.ProductId);
        Assert.Equal("DruChi Commerce", identity.ProductName);
    }
}
