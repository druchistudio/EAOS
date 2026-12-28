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
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("EAOS")]
    [InlineData("eaos platform")]
    [InlineData("-eaos")]
    [InlineData("eaos-")]
    [InlineData("eaos--platform")]
    [InlineData("eaos_platform")]
    public void Platform_identity_rejects_invalid_platform_identifiers(string value)
    {
        var options = new PlatformHostOptions { PlatformId = value };

        var exception = Assert.Throws<InvalidOperationException>(() => options.Validate());

        Assert.Contains("PlatformHost:PlatformId", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" DruChi")]
    [InlineData("DruChi ")]
    public void Platform_identity_rejects_invalid_platform_display_names(string value)
    {
        var options = new PlatformHostOptions { PlatformName = value };

        var exception = Assert.Throws<InvalidOperationException>(() => options.Validate());

        Assert.Contains("PlatformHost:PlatformName", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("DruChi-Studio")]
    [InlineData("dru chi")]
    [InlineData("-commerce")]
    [InlineData("commerce-")]
    [InlineData("commerce--api")]
    [InlineData("commerce_api")]
    public void Platform_identity_rejects_invalid_product_identifiers(string value)
    {
        var options = new PlatformHostOptions { ProductId = value };

        var exception = Assert.Throws<InvalidOperationException>(() => options.Validate());

        Assert.Contains("PlatformHost:ProductId", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" DruChi Studio")]
    [InlineData("DruChi Studio ")]
    public void Platform_identity_rejects_invalid_product_display_names(string value)
    {
        var options = new PlatformHostOptions { ProductName = value };

        var exception = Assert.Throws<InvalidOperationException>(() => options.Validate());

        Assert.Contains("PlatformHost:ProductName", exception.Message);
    }

    [Fact]
    public void Contract_factory_rejects_invalid_options_instead_of_publishing_an_invalid_identity()
    {
        var options = new PlatformHostOptions { ProductId = "DruChi-Commerce" };

        var exception = Assert.Throws<InvalidOperationException>(
            () => PlatformInfoContractFactory.Create(options));

        Assert.Contains("PlatformHost:ProductId", exception.Message);
    }

}
