extern alias SaaSHost;

using System.Net;
using System.Text.Json;
using EAOS.Infrastructure.AppConfiguration;
using EAOS.SaaSManagement.AdminExperience;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Hosting;

namespace EAOS.SaaSManagement.ApiTests;

[Collection("SaaSApi")]
public sealed class AdminExperienceStudioBlockApiTests : IDisposable
{
    private const string Base = "/api/v1/admin-experience";
    private readonly ApiSqlFixture _fixture;
    private readonly List<IDisposable> _disposables = [];

    public AdminExperienceStudioBlockApiTests(ApiSqlFixture fixture) => _fixture = fixture;

    public void Dispose()
    {
        foreach (var disposable in _disposables) disposable.Dispose();
    }

    [Fact]
    public async Task Development_host_seeds_sql_persisted_element_and_block_catalogue_records()
    {
        using var client = CreateClient();
        var elements = JsonDocument.Parse(await (await client.GetAsync($"{Base}/assets?type=elements")).Content.ReadAsStringAsync()).RootElement.GetProperty("items");
        var blocks = JsonDocument.Parse(await (await client.GetAsync($"{Base}/assets?type=blocks")).Content.ReadAsStringAsync()).RootElement.GetProperty("items");
        Assert.Contains(elements.EnumerateArray(), item => item.GetProperty("assetKey").GetString() == "studio-button");
        var studioButton = elements.EnumerateArray().Single(item => item.GetProperty("assetKey").GetString() == "studio-button");
        Assert.Equal("Published", studioButton.GetProperty("latestPublished").GetProperty("status").GetString());
        Assert.Equal("Platform", studioButton.GetProperty("latestPublished").GetProperty("scope").GetProperty("kind").GetString());
        var expectedBlocks = new[]
        {
            "manufacturing-hero-cta", "manufacturing-rfq-action", "retail-offer-action", "retail-product-action",
            "healthcare-appointment-action", "hospitality-booking-action", "education-enrolment-action", "real-estate-enquiry-action"
        };
        foreach (var key in expectedBlocks)
            Assert.Contains(blocks.EnumerateArray(), item => item.GetProperty("assetKey").GetString() == key);

        var elementVersionId = studioButton.GetProperty("latestPublished").GetProperty("versionId").GetGuid();
        var elementAsset = await client.GetAsync($"{Base}/assets/elements/studio-button");
        Assert.Equal(HttpStatusCode.OK, elementAsset.StatusCode);

        foreach (var block in blocks.EnumerateArray().Where(item => expectedBlocks.Contains(item.GetProperty("assetKey").GetString())))
        {
            var key = block.GetProperty("assetKey").GetString();
            var versionId = block.GetProperty("latestPublished").GetProperty("versionId").GetGuid();
            Assert.Equal("Published", block.GetProperty("latestPublished").GetProperty("status").GetString());
            Assert.Equal("Platform", block.GetProperty("latestPublished").GetProperty("scope").GetProperty("kind").GetString());
            var document = JsonDocument.Parse(await (await client.GetAsync($"{Base}/documents/{versionId}")).Content.ReadAsStringAsync()).RootElement;
            var pin = document.GetProperty("document").GetProperty("children")[0].GetProperty("element");
            Assert.Equal(elementVersionId, pin.GetProperty("versionId").GetGuid());
            Assert.False(string.IsNullOrWhiteSpace(document.GetProperty("document").GetProperty("display").GetProperty("category").GetString()));
            Assert.Equal(document.GetProperty("checksum").GetString(), block.GetProperty("latestPublished").GetProperty("checksum").GetString());
            Assert.False(string.IsNullOrWhiteSpace(key));
        }

        await using var connection = new SqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        Assert.Equal(1, await Scalar(connection, "SELECT COUNT(*) FROM saas.AdminExperienceAsset WHERE OwnerId = N'platform' AND AssetType = N'Element' AND AssetKey = N'studio-button'"));
        Assert.Equal(8, await Scalar(connection, "SELECT COUNT(*) FROM saas.AdminExperienceAsset WHERE OwnerId = N'platform' AND AssetType = N'Block' AND AssetKey IN (N'manufacturing-hero-cta', N'manufacturing-rfq-action', N'retail-offer-action', N'retail-product-action', N'healthcare-appointment-action', N'hospitality-booking-action', N'education-enrolment-action', N'real-estate-enquiry-action')"));
        Assert.Equal(9, await Scalar(connection, "SELECT COUNT(*) FROM saas.AdminExperienceAudit WHERE OwnerId = N'platform' AND Action = N'system.seeded' AND ((AssetType = N'Element' AND AssetKey = N'studio-button') OR AssetKey IN (N'manufacturing-hero-cta', N'manufacturing-rfq-action', N'retail-offer-action', N'retail-product-action', N'healthcare-appointment-action', N'hospitality-booking-action', N'education-enrolment-action', N'real-estate-enquiry-action'))"));

        using var second = CreateClient();
        var again = JsonDocument.Parse(await (await second.GetAsync($"{Base}/assets?type=blocks")).Content.ReadAsStringAsync()).RootElement.GetProperty("items");
        foreach (var key in expectedBlocks)
            Assert.Contains(again.EnumerateArray(), item => item.GetProperty("assetKey").GetString() == key);
        Assert.Equal(1, await Scalar(connection, "SELECT COUNT(*) FROM saas.AdminExperienceAsset WHERE OwnerId = N'platform' AND AssetType = N'Element' AND AssetKey = N'studio-button'"));
        Assert.Equal(9, await Scalar(connection, "SELECT COUNT(*) FROM saas.AdminExperienceVersion v INNER JOIN saas.AdminExperienceAsset a ON a.Id = v.AssetId WHERE a.OwnerId = N'platform' AND ((a.AssetType = N'Element' AND a.AssetKey = N'studio-button') OR a.AssetKey IN (N'manufacturing-hero-cta', N'manufacturing-rfq-action', N'retail-offer-action', N'retail-product-action', N'healthcare-appointment-action', N'hospitality-booking-action', N'education-enrolment-action', N'real-estate-enquiry-action'))"));
    }

    private HttpClient CreateClient()
    {
        Environment.SetEnvironmentVariable("DevelopmentIdentity__Enabled", "true");
        Environment.SetEnvironmentVariable("DevelopmentIdentity__ActorId", "dev-platform-administrator");
        Environment.SetEnvironmentVariable("DevelopmentIdentity__PlatformOwnerId", "platform");
        Environment.SetEnvironmentVariable(SaaSManagementConnection.EnvironmentVariable, _fixture.ConnectionString);
        var factory = new WebApplicationFactory<SaaSHost::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Development);
            builder.UseContentRoot(ContentRoot("EAOS.SaaSManagement.Host"));
        });
        _disposables.Add(factory);
        return factory.CreateClient();
    }

    private static async Task<int> Scalar(SqlConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private static string ContentRoot(string project)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "server", project, project + ".csproj");
            if (File.Exists(candidate)) return Path.GetDirectoryName(candidate)!;
            directory = directory.Parent;
        }
        throw new InvalidOperationException($"Could not locate {project}.");
    }
}
