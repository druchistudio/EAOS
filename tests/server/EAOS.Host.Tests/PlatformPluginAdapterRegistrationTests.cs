using EAOS.Host.PlatformFoundation;
using EAOS.PluginInstallation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EAOS.Host.Tests;

public sealed class PlatformPluginAdapterRegistrationTests
{
    [Fact]
    public void Composition_and_runtime_activation_are_registered_as_separate_host_adapters()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-plugin-adapters-" + Guid.NewGuid().ToString("N"));
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("PlatformAuthoring:Directory", directory));
        using var client = factory.CreateClient();

        var composition = factory.Services.GetRequiredService<IPluginApplicationCompositionReader>();
        var runtime = factory.Services.GetRequiredService<IPluginRuntimeActivationGate>();

        Assert.IsType<OnboardingPluginCompositionReader>(composition);
        Assert.IsType<OnboardingPluginRuntimeActivationGate>(runtime);
        Assert.NotSame(composition, runtime);
    }
}
