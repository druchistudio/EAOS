using System.Diagnostics;
using System.Net;
using System.Text.Json;
using EAOS.Host.PlatformFoundation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EAOS.Host.Tests;

public sealed class IdentityTokenConfigurationTests
{
    [Fact]
    public void Access_and_refresh_lifetimes_bind_from_configuration()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [IdentityTokenOptions.AccessMinutesKey] = "15",
            [IdentityTokenOptions.RefreshMinutesKey] = "480"
        }).Build();

        var tokens = IdentityTokenOptions.From(configuration);
        Assert.Equal(TimeSpan.FromMinutes(15), tokens.AccessLifetime);
        Assert.Equal(TimeSpan.FromMinutes(480), tokens.RefreshLifetime);
        IdentityTokenOptions.RequireConfigured(configuration);
    }

    [Fact]
    public void Development_configuration_supplies_the_intended_lifetimes()
    {
        var configuration = LoadHostConfiguration("Development");
        Assert.Equal("15", configuration[IdentityTokenOptions.AccessMinutesKey]);
        Assert.Equal("480", configuration[IdentityTokenOptions.RefreshMinutesKey]);

        var tokens = IdentityTokenOptions.From(configuration);
        Assert.Equal(TimeSpan.FromMinutes(15), tokens.AccessLifetime);
        Assert.Equal(TimeSpan.FromMinutes(480), tokens.RefreshLifetime);
        IdentityTokenOptions.RequireConfigured(configuration);
    }

    [Fact]
    public void Environment_variables_override_development_configuration()
    {
        var previousAccess = Environment.GetEnvironmentVariable("IdentityTokens__AccessMinutes");
        var previousRefresh = Environment.GetEnvironmentVariable("IdentityTokens__RefreshMinutes");
        try
        {
            Environment.SetEnvironmentVariable("IdentityTokens__AccessMinutes", "20");
            Environment.SetEnvironmentVariable("IdentityTokens__RefreshMinutes", "600");
            var configuration = LoadHostConfiguration("Development", includeEnvironment: true);
            var tokens = IdentityTokenOptions.From(configuration);
            Assert.Equal(TimeSpan.FromMinutes(20), tokens.AccessLifetime);
            Assert.Equal(TimeSpan.FromMinutes(600), tokens.RefreshLifetime);
        }
        finally
        {
            Environment.SetEnvironmentVariable("IdentityTokens__AccessMinutes", previousAccess);
            Environment.SetEnvironmentVariable("IdentityTokens__RefreshMinutes", previousRefresh);
        }
    }

    [Fact]
    public void Missing_access_lifetime_identifies_the_configuration_key()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [IdentityTokenOptions.RefreshMinutesKey] = "480"
        }).Build();
        var error = Assert.Throws<InvalidOperationException>(() => IdentityTokenOptions.RequireConfigured(configuration));
        Assert.Contains(IdentityTokenOptions.AccessMinutesKey, error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("SigningKey", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Missing_refresh_lifetime_identifies_the_configuration_key()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [IdentityTokenOptions.AccessMinutesKey] = "15"
        }).Build();
        var error = Assert.Throws<InvalidOperationException>(() => IdentityTokenOptions.RequireConfigured(configuration));
        Assert.Contains(IdentityTokenOptions.RefreshMinutesKey, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0", "480")]
    [InlineData("-1", "480")]
    [InlineData("abc", "480")]
    [InlineData("15", "0")]
    [InlineData("15", "-5")]
    [InlineData("15", "nope")]
    public void Invalid_or_non_positive_lifetimes_are_rejected(string access, string refresh)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [IdentityTokenOptions.AccessMinutesKey] = access,
            [IdentityTokenOptions.RefreshMinutesKey] = refresh
        }).Build();
        Assert.Throws<InvalidOperationException>(() => IdentityTokenOptions.RequireConfigured(configuration));
    }

    [Fact]
    public void Refresh_lifetime_shorter_than_access_lifetime_is_rejected()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [IdentityTokenOptions.AccessMinutesKey] = "30",
            [IdentityTokenOptions.RefreshMinutesKey] = "15"
        }).Build();
        var error = Assert.Throws<InvalidOperationException>(() => IdentityTokenOptions.RequireConfigured(configuration));
        Assert.Contains(IdentityTokenOptions.RefreshMinutesKey, error.Message, StringComparison.Ordinal);
        Assert.Contains(IdentityTokenOptions.AccessMinutesKey, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Production_configuration_does_not_inherit_development_defaults()
    {
        var production = LoadHostConfiguration("Production");
        Assert.True(string.IsNullOrWhiteSpace(production[IdentityTokenOptions.AccessMinutesKey]));
        Assert.True(string.IsNullOrWhiteSpace(production[IdentityTokenOptions.RefreshMinutesKey]));
        var error = Assert.Throws<InvalidOperationException>(() => IdentityProductionConfiguration.Require(false, production));
        Assert.Contains(IdentityTokenOptions.AccessMinutesKey, error.Message, StringComparison.Ordinal);

        using var document = JsonDocument.Parse(File.ReadAllText(HostFile("appsettings.json")));
        Assert.False(document.RootElement.TryGetProperty("IdentityTokens", out _));
    }

    [Fact]
    public void Normal_startup_configuration_path_loads_development_lifetimes_without_manual_environment_commands()
    {
        var previousAccess = Environment.GetEnvironmentVariable("IdentityTokens__AccessMinutes");
        var previousRefresh = Environment.GetEnvironmentVariable("IdentityTokens__RefreshMinutes");
        try
        {
            Environment.SetEnvironmentVariable("IdentityTokens__AccessMinutes", null);
            Environment.SetEnvironmentVariable("IdentityTokens__RefreshMinutes", null);
            var configuration = LoadHostConfiguration("Development", includeEnvironment: true);
            IdentityTokenOptions.RequireConfigured(configuration);
            var tokens = IdentityTokenOptions.From(configuration);
            Assert.Equal(TimeSpan.FromMinutes(15), tokens.AccessLifetime);
            Assert.Equal(TimeSpan.FromMinutes(480), tokens.RefreshLifetime);
        }
        finally
        {
            Environment.SetEnvironmentVariable("IdentityTokens__AccessMinutes", previousAccess);
            Environment.SetEnvironmentVariable("IdentityTokens__RefreshMinutes", previousRefresh);
        }

        var script = File.ReadAllText(Path.Combine(RepositoryRoot(), "start-druchi-studio.ps1"));
        Assert.Contains("Import-LocalIdentityTokenLifetimes", script, StringComparison.Ordinal);
        Assert.DoesNotContain("SMP sign-in stays unavailable until IdentityTokens__AccessMinutes", script, StringComparison.Ordinal);
        Assert.Contains("Development Host configuration supplies IdentityTokens:AccessMinutes", script, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Development_host_startup_binds_configured_token_lifetimes()
    {
        var previousAccess = Environment.GetEnvironmentVariable("IdentityTokens__AccessMinutes");
        var previousRefresh = Environment.GetEnvironmentVariable("IdentityTokens__RefreshMinutes");
        try
        {
            Environment.SetEnvironmentVariable("IdentityTokens__AccessMinutes", null);
            Environment.SetEnvironmentVariable("IdentityTokens__RefreshMinutes", null);
            using var factory = new WebApplicationFactory<Program>();
            using var client = factory.CreateClient();
            var health = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);

            var tokens = factory.Services.GetRequiredService<IdentityTokenOptions>();
            Assert.Equal(TimeSpan.FromMinutes(15), tokens.AccessLifetime);
            Assert.Equal(TimeSpan.FromMinutes(480), tokens.RefreshLifetime);
        }
        finally
        {
            Environment.SetEnvironmentVariable("IdentityTokens__AccessMinutes", previousAccess);
            Environment.SetEnvironmentVariable("IdentityTokens__RefreshMinutes", previousRefresh);
        }
    }

    [Fact]
    public void Production_host_startup_fails_without_explicit_token_lifetimes()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
        });
        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains(IdentityTokenOptions.AccessMinutesKey, Flatten(error), StringComparison.Ordinal);
    }

    [Fact]
    public void Startup_script_loads_optional_runtime_overrides_without_requiring_manual_environment_commands()
    {
        var scriptPath = Path.Combine(RepositoryRoot(), "start-druchi-studio.ps1");
        var command = """
            $ErrorActionPreference = 'Stop'
            $scriptPath = $env:EAOS_STARTUP_SCRIPT
            $tokens = $null
            $errors = $null
            $ast = [System.Management.Automation.Language.Parser]::ParseFile($scriptPath, [ref]$tokens, [ref]$errors)
            if ($errors.Count -gt 0) { throw ($errors | Out-String) }
            $functionAst = $ast.Find({ param($node) $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Import-LocalIdentityTokenLifetimes' }, $true)
            if ($null -eq $functionAst) { throw 'Import-LocalIdentityTokenLifetimes was not found.' }
            $repoRoot = Split-Path -Parent $scriptPath
            $functionText = $functionAst.Extent.Text.Replace('$PSScriptRoot', ("'{0}'" -f $repoRoot.Replace("'", "''")))
            Invoke-Expression $functionText
            Remove-Item Env:IdentityTokens__AccessMinutes -ErrorAction SilentlyContinue
            Remove-Item Env:IdentityTokens__RefreshMinutes -ErrorAction SilentlyContinue
            Import-LocalIdentityTokenLifetimes
            foreach ($name in @('IdentityTokens__AccessMinutes', 'IdentityTokens__RefreshMinutes')) {
                $value = [Environment]::GetEnvironmentVariable($name)
                if (-not [string]::IsNullOrWhiteSpace($value) -and $value -notmatch '^[1-9][0-9]*$') {
                    throw "The startup script set an invalid optional override for $name."
                }
            }
            $env:IdentityTokens__AccessMinutes = '20'
            $env:IdentityTokens__RefreshMinutes = '600'
            Import-LocalIdentityTokenLifetimes
            if ($env:IdentityTokens__AccessMinutes -ne '20' -or $env:IdentityTokens__RefreshMinutes -ne '600') { throw 'The startup script overwrote existing environment overrides.' }
            Write-Output 'startup-script-ok'
            """;

        var start = new ProcessStartInfo
        {
            FileName = OperatingSystem.IsWindows() ? "powershell.exe" : "pwsh",
            ArgumentList = { "-NoProfile", "-NonInteractive", "-Command", command },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        start.Environment["EAOS_STARTUP_SCRIPT"] = scriptPath;
        start.Environment.Remove("IdentityTokens__AccessMinutes");
        start.Environment.Remove("IdentityTokens__RefreshMinutes");

        using var process = Process.Start(start) ?? throw new InvalidOperationException("PowerShell did not start.");
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        if (!process.WaitForExit(30000))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("The startup script configuration check did not finish.");
        }
        Assert.True(process.ExitCode == 0, output + error);
        Assert.Contains("startup-script-ok", output, StringComparison.Ordinal);
    }

    private static string Flatten(Exception error)
    {
        var messages = new List<string>();
        for (var current = error; current is not null; current = current.InnerException)
            messages.Add(current.Message);
        if (error is AggregateException aggregate)
            messages.AddRange(aggregate.InnerExceptions.Select(Flatten));
        return string.Join(" ", messages);
    }

    private static IConfiguration LoadHostConfiguration(string environment, bool includeEnvironment = false)
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(HostDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true);
        if (includeEnvironment)
            builder.AddEnvironmentVariables();
        return builder.Build();
    }

    private static string HostFile(string name) => Path.Combine(HostDirectory(), name);

    private static string HostDirectory() => Path.Combine(RepositoryRoot(), "src", "server", "EAOS.Host");

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "EAOS.sln")))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new InvalidOperationException("The repository root was not found.");
    }
}
