using System.Text.Json;
using EAOS.SaaSManagement.AdminExperience;

namespace EAOS.AppConfiguration.UnitTests;

public sealed class AdminExperienceStudioBlockLifecycleTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task Published_element_can_be_pinned_by_a_block_that_validates_and_publishes()
    {
        var harness = new AdminExperienceHarness();
        var elementVersionId = await harness.PublishNewAsync(AdminExperienceAssetTypes.Element, "studio-button", ElementDocument());
        var element = await harness.Store.FindAssetAsync("platform", AdminExperienceAssetTypes.Element, "studio-button", Ct);
        Assert.NotNull(element);

        var created = await harness.CreateAsync(AdminExperienceAssetTypes.Block, "manufacturing-hero-cta", BlockDocument(element!.Id, elementVersionId));
        Assert.True(created.Ok, created.Detail);
        var draft = await harness.Store.FindVersionAsync("platform", AdminExperienceFixtures.VersionId(created), Ct);
        Assert.NotNull(draft);
        using var references = JsonDocument.Parse(draft!.ReferencesJson);
        var reference = Assert.Single(references.RootElement.EnumerateArray());
        Assert.Equal("studio-button", reference.GetProperty("assetKey").GetString());
        Assert.Equal(elementVersionId, reference.GetProperty("versionId").GetGuid());

        var publishedId = await harness.AdvanceAsync(AdminExperienceAssetTypes.Block, "manufacturing-hero-cta", created);
        var published = await harness.Store.FindVersionAsync("platform", publishedId, Ct);
        Assert.Equal(AdminExperienceStatuses.Published, published!.Status);
        Assert.Equal(published.Checksum, published.ValidatedChecksum);
        Assert.Equal(published.Checksum, AdminExperienceJson.Sha256Hex(published.Document));
    }

    [Fact]
    public async Task Block_validation_rejects_unpublished_or_mismatched_element_dependencies()
    {
        var harness = new AdminExperienceHarness();
        var createdElement = await harness.CreateAsync(AdminExperienceAssetTypes.Element, "studio-button", ElementDocument());
        var draftElementId = AdminExperienceFixtures.VersionId(createdElement);
        var element = await harness.Store.FindAssetAsync("platform", AdminExperienceAssetTypes.Element, "studio-button", Ct);

        var unpublished = await harness.CreateAsync(AdminExperienceAssetTypes.Block, "draft-dep-block", BlockDocument(element!.Id, draftElementId));
        var unpublishedId = AdminExperienceFixtures.VersionId(unpublished);
        var unpublishedCheck = await harness.Service.ValidateAsync(harness.Reviewer, AdminExperienceAssetTypes.Block, "draft-dep-block", unpublishedId, null, Ct);
        Assert.True(unpublishedCheck.Ok);
        Assert.False(unpublishedCheck.Body!.Value.GetProperty("ok").GetBoolean());
        var unpublishedCodes = unpublishedCheck.Body.Value.GetProperty("issues").EnumerateArray().Select(item => item.GetProperty("code").GetString()).ToArray();
        Assert.Contains("BLOCK_REFERENCE_NOT_PUBLISHED", unpublishedCodes);

        var missing = await harness.CreateAsync(AdminExperienceAssetTypes.Block, "missing-dep-block", BlockDocument(Guid.NewGuid(), Guid.NewGuid()));
        var missingId = AdminExperienceFixtures.VersionId(missing);
        var missingCheck = await harness.Service.ValidateAsync(harness.Reviewer, AdminExperienceAssetTypes.Block, "missing-dep-block", missingId, null, Ct);
        Assert.False(missingCheck.Body!.Value.GetProperty("ok").GetBoolean());
        var missingCodes = missingCheck.Body.Value.GetProperty("issues").EnumerateArray().Select(item => item.GetProperty("code").GetString()).ToArray();
        Assert.Contains("BLOCK_REFERENCE_UNRESOLVED", missingCodes);
    }

    [Fact]
    public async Task Seeded_block_versions_remain_valid_when_copied_into_a_new_draft()
    {
        var harness = new AdminExperienceHarness();
        Assert.Equal(8, await harness.Service.SeedStudioBlocksAsync("platform", Ct));
        var created = await harness.NewVersionAsync(AdminExperienceAssetTypes.Block, "manufacturing-hero-cta");
        Assert.True(created.Ok, created.Detail);
        var submitted = await harness.Service.SubmitAsync(harness.Author, AdminExperienceAssetTypes.Block, "manufacturing-hero-cta", AdminExperienceFixtures.VersionId(created), AdminExperienceFixtures.Token(created), Ct);
        var validated = await harness.Service.ValidateAsync(harness.Reviewer, AdminExperienceAssetTypes.Block, "manufacturing-hero-cta", AdminExperienceFixtures.VersionId(created), AdminExperienceFixtures.Token(submitted), Ct);
        Assert.True(validated.Body!.Value.GetProperty("ok").GetBoolean(), validated.Body.Value.GetRawText());
    }

    private static JsonElement ElementDocument() => AdminExperienceFixtures.Json("""
        {
          "schemaVersion": 1,
          "exportId": "eaos.ui.Button",
          "display": { "name": "Button", "category": "Actions", "description": "Triggers an approved user action." },
          "compatibility": { "uiPackage": "@eaos/ui", "runtimeMin": "1.0.1", "runtimeMaxMajor": 1 },
          "properties": {
            "type": "object",
            "additionalProperties": false,
            "properties": {
              "content": { "type": "string", "minLength": 1, "maxLength": 120 },
              "variant": { "type": "string", "enum": ["default", "secondary", "outline", "ghost", "success", "danger", "info"] },
              "size": { "type": "string", "enum": ["sm", "md", "lg"] },
              "disabled": { "type": "boolean" },
              "type": { "type": "string", "enum": ["button", "submit", "reset"] }
            },
            "required": ["content"]
          },
          "slots": []
        }
        """);

    private static JsonElement BlockDocument(Guid assetId, Guid versionId) => AdminExperienceFixtures.Json($$"""
        {
          "schemaVersion": 1,
          "display": { "name": "Manufacturing Hero CTA", "category": "Manufacturing", "description": "Primary call to action for a manufacturing capability hero." },
          "layout": { "kind": "stack", "gapToken": "space-2", "responsive": { "small": "stack", "medium": "stack", "large": "stack" } },
          "slots": [{ "id": "action", "allowedChildTypes": ["Element"], "minItems": 1, "maxItems": 1 }],
          "children": [{ "slotId": "action", "order": 0, "element": { "assetId": "{{assetId}}", "versionId": "{{versionId}}" }, "propertyDefaults": { "content": "Explore Capabilities", "variant": "default", "size": "md", "disabled": false, "type": "button" } }]
        }
        """);
}
