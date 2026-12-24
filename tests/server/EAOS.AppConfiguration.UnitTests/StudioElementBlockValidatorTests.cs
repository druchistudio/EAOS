using System.Text.Json;
using System.Text.Json.Nodes;
using EAOS.SaaSManagement.AdminExperience;

namespace EAOS.AppConfiguration.UnitTests;

public sealed class StudioElementBlockValidatorTests
{
    private static readonly Guid RootAssetId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid RootVersionId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ChildAssetId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid ChildVersionId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid ElementAssetId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid ElementVersionId = Guid.Parse("66666666-6666-6666-6666-666666666666");

    [Fact]
    public void Element_ButtonContract_IsAccepted()
    {
        var result = AdminExperienceDocumentValidator.Validate(
            AdminExperienceAssetTypes.Element, "studio-button", Json(ElementDocument), "Button", "Button element");

        Assert.True(result.Ok, string.Join("; ", result.Issues.Select(issue => $"{issue.Code}:{issue.Path}")));
    }

    [Fact]
    public void Element_RejectsUnregisteredExportAndOpenPropertySchema()
    {
        var document = ElementDocument.Replace("eaos.ui.Button", "eaos.ui.Unknown", StringComparison.Ordinal)
            .Replace("\"additionalProperties\": false", "\"additionalProperties\": true", StringComparison.Ordinal);

        var result = AdminExperienceDocumentValidator.Validate(
            AdminExperienceAssetTypes.Element, "studio-button", Json(document), "Button", "Button element");

        Assert.Contains(result.Issues, issue => issue.Code == "ELEMENT_EXPORT_UNAVAILABLE");
        Assert.Contains(result.Issues, issue => issue.Code == "PROPERTY_SCHEMA_OPEN_OBJECT");
    }

    [Fact]
    public void Block_WithTypedElementSlot_IsAccepted()
    {
        var result = AdminExperienceDocumentValidator.Validate(
            AdminExperienceAssetTypes.Block, "cta-block", Json(BlockDocument(ChildAssetId, ChildVersionId, "Element")), "CTA", "CTA block");

        Assert.True(result.Ok, string.Join("; ", result.Issues.Select(issue => $"{issue.Code}:{issue.Path}")));
    }

    [Fact]
    public void Block_RejectsChildTypeNotAllowedBySlot()
    {
        var document = BlockDocument(ChildAssetId, ChildVersionId, "Block")
            .Replace("\"allowedChildTypes\": [\"Block\"]", "\"allowedChildTypes\": [\"Element\"]", StringComparison.Ordinal);
        var result = AdminExperienceDocumentValidator.Validate(
            AdminExperienceAssetTypes.Block, "cta-block", Json(document), "CTA", "CTA block");

        Assert.Contains(result.Issues, issue => issue.Code == "BLOCK_SLOT_CHILD_TYPE");
    }

    [Fact]
    public async Task DependencyGraph_ValidatesElementDefaultsAgainstExactPinnedSchema()
    {
        var block = BlockDocument(ElementAssetId, ElementVersionId, "Element")
            .Replace("\"propertyDefaults\": {}", "\"propertyDefaults\": { \"content\": 42 }", StringComparison.Ordinal);
        var store = new FakeAdminExperienceStore(
            new AdminAssetVersionRow { Id = ElementVersionId, AssetId = ElementAssetId, Status = AdminExperienceStatuses.Published, Document = ElementDocument },
            new AdminAssetRow { Id = ElementAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Element, AssetKey = "button" });

        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(block), store, CancellationToken.None);

        Assert.Contains(issues, issue => issue.Code == "ELEMENT_DEFAULT_TYPE");
    }

    [Fact]
    public async Task DependencyGraph_RejectsDefaultsForUnknownElementProperty()
    {
        var block = BlockDocument(ElementAssetId, ElementVersionId, "Element")
            .Replace("\"propertyDefaults\": {}", "\"propertyDefaults\": { \"onClick\": \"alert(1)\" }", StringComparison.Ordinal);
        var store = new FakeAdminExperienceStore(
            new AdminAssetVersionRow { Id = ElementVersionId, AssetId = ElementAssetId, Status = AdminExperienceStatuses.Published, Document = ElementDocument },
            new AdminAssetRow { Id = ElementAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Element, AssetKey = "button" });

        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(block), store, CancellationToken.None);

        Assert.Contains(issues, issue => issue.Code == "ELEMENT_DEFAULT_PROPERTY_UNKNOWN");
    }

    [Fact]
    public void Block_RejectsSlotBelowMinimumCardinality()
    {
        var document = JsonNode.Parse(BlockDocument(ChildAssetId, ChildVersionId, "Element"))!.AsObject();
        document["children"] = new JsonArray();
        var result = AdminExperienceDocumentValidator.Validate(
            AdminExperienceAssetTypes.Block, "cta-block", Json(document.ToJsonString()), "CTA", "CTA block");

        Assert.Contains(result.Issues, issue => issue.Code == "BLOCK_SLOT_CARDINALITY");
    }

    [Fact]
    public void Block_RejectsSlotAboveMaximumCardinality()
    {
        var document = JsonNode.Parse(BlockDocument(ChildAssetId, ChildVersionId, "Element"))!.AsObject();
        var children = (JsonArray)document["children"]!;
        var first = children[0]!.ToJsonString();
        for (var index = 0; index < 5; index++)
            children.Add(JsonNode.Parse(first));
        var result = AdminExperienceDocumentValidator.Validate(
            AdminExperienceAssetTypes.Block, "cta-block", Json(document.ToJsonString()), "CTA", "CTA block");

        Assert.Contains(result.Issues, issue => issue.Code == "BLOCK_SLOT_CARDINALITY");
    }

    [Fact]
    public async Task DependencyGraph_AcceptsValidElementDefaults()
    {
        var block = BlockDocument(ElementAssetId, ElementVersionId, "Element")
            .Replace("\"propertyDefaults\": {}", "\"propertyDefaults\": { \"content\": \"Continue\", \"disabled\": true }", StringComparison.Ordinal);
        var store = new FakeAdminExperienceStore(
            new AdminAssetVersionRow { Id = ElementVersionId, AssetId = ElementAssetId, Status = AdminExperienceStatuses.Published, Document = ElementDocument },
            new AdminAssetRow { Id = ElementAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Element, AssetKey = "button" });

        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(block), store, CancellationToken.None);

        Assert.Empty(issues);
    }

    [Fact]
    public async Task DependencyGraph_CachesOwnerScopedAssetListsByChildType()
    {
        var secondVersionId = Guid.Parse("77777777-7777-7777-7777-777777777777");
        var document = JsonNode.Parse(BlockDocument(ElementAssetId, ElementVersionId, "Element"))!.AsObject();
        var children = (JsonArray)document["children"]!;
        var secondChild = JsonNode.Parse(children[0]!.ToJsonString())!.AsObject();
        secondChild["element"]!["versionId"] = secondVersionId.ToString();
        children.Add(secondChild);
        var store = new FakeAdminExperienceStore(
            new AdminAssetVersionRow { Id = ElementVersionId, AssetId = ElementAssetId, Status = AdminExperienceStatuses.Published, Document = ElementDocument },
            new AdminAssetVersionRow { Id = secondVersionId, AssetId = ElementAssetId, Status = AdminExperienceStatuses.Published, Document = ElementDocument },
            new AdminAssetRow { Id = ElementAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Element, AssetKey = "button" });

        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(document.ToJsonString()), store, CancellationToken.None);

        Assert.Empty(issues);
        Assert.Equal(1, store.ListAssetsCallCount);
    }

    [Fact]
    public async Task DependencyGraph_RejectsMissingPinnedVersion()
    {
        var block = BlockDocument(ElementAssetId, ElementVersionId, "Element");
        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(block), new FakeAdminExperienceStore(), CancellationToken.None);

        Assert.Contains(issues, issue => issue.Code == "BLOCK_REFERENCE_UNRESOLVED");
    }

    [Fact]
    public async Task DependencyGraph_RejectsNonPublishedPinnedVersion()
    {
        var store = new FakeAdminExperienceStore(
            new AdminAssetVersionRow { Id = ElementVersionId, AssetId = ElementAssetId, Status = AdminExperienceStatuses.Draft, Document = ElementDocument },
            new AdminAssetRow { Id = ElementAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Element, AssetKey = "button" });
        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(BlockDocument(ElementAssetId, ElementVersionId, "Element")), store, CancellationToken.None);

        Assert.Contains(issues, issue => issue.Code == "BLOCK_REFERENCE_NOT_PUBLISHED");
    }

    [Fact]
    public async Task DependencyGraph_RejectsPinnedDependencyChecksumMismatch()
    {
        var store = new FakeAdminExperienceStore(
            new AdminAssetVersionRow { Id = ElementVersionId, AssetId = ElementAssetId, Status = AdminExperienceStatuses.Published, Document = ElementDocument, Checksum = "invalid" },
            new AdminAssetRow { Id = ElementAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Element, AssetKey = "button" });
        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(BlockDocument(ElementAssetId, ElementVersionId, "Element")), store, CancellationToken.None);

        Assert.Contains(issues, issue => issue.Code == "BLOCK_REFERENCE_CHECKSUM");
    }

    [Fact]
    public async Task DependencyGraph_RejectsRuntimeIncompatiblePinnedDependency()
    {
        var store = new FakeAdminExperienceStore(
            new AdminAssetVersionRow { Id = ElementVersionId, AssetId = ElementAssetId, Status = AdminExperienceStatuses.Published, Document = ElementDocument, RuntimeMin = "99.0.0" },
            new AdminAssetRow { Id = ElementAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Element, AssetKey = "button" });
        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(BlockDocument(ElementAssetId, ElementVersionId, "Element")), store, CancellationToken.None);

        Assert.Contains(issues, issue => issue.Code == "BLOCK_REFERENCE_INCOMPATIBLE");
    }

    [Fact]
    public async Task DependencyGraph_RejectsDuplicatePropertiesInPinnedDependency()
    {
        var invalidElement = ElementDocument.Replace(
            "\"schemaVersion\": 1,", "\"schemaVersion\": 1, \"schemaVersion\": 1,", StringComparison.Ordinal);
        var store = new FakeAdminExperienceStore(
            new AdminAssetVersionRow { Id = ElementVersionId, AssetId = ElementAssetId, Status = AdminExperienceStatuses.Published, Document = invalidElement },
            new AdminAssetRow { Id = ElementAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Element, AssetKey = "button" });
        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(BlockDocument(ElementAssetId, ElementVersionId, "Element")), store, CancellationToken.None);

        Assert.Contains(issues, issue => issue.Code == "DUPLICATE_PROPERTY");
    }

    [Fact]
    public async Task DependencyGraph_RejectsCrossOwnerPinnedVersion()
    {
        var store = new FakeAdminExperienceStore(
            new AdminAssetVersionRow { Id = ElementVersionId, AssetId = ElementAssetId, Status = AdminExperienceStatuses.Published, Document = ElementDocument },
            new AdminAssetRow { Id = ElementAssetId, OwnerId = "another-owner", AssetType = AdminExperienceAssetTypes.Element, AssetKey = "button" });
        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(BlockDocument(ElementAssetId, ElementVersionId, "Element")), store, CancellationToken.None);

        Assert.Contains(issues, issue => issue.Code == "BLOCK_REFERENCE_UNRESOLVED");
    }

    [Fact]
    public async Task DependencyGraph_EnforcesConfiguredNestingDepth()
    {
        var nestedBlock = BlockDocument(ElementAssetId, ElementVersionId, "Element");
        var store = new FakeAdminExperienceStore(
            new AdminAssetVersionRow { Id = ChildVersionId, AssetId = ChildAssetId, Status = AdminExperienceStatuses.Published, Document = nestedBlock },
            new AdminAssetRow { Id = ChildAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Block, AssetKey = "nested" });
        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(BlockDocument(ChildAssetId, ChildVersionId, "Block")),
            store, CancellationToken.None, maximumNestingDepth: 1);

        Assert.Contains(issues, issue => issue.Code == "BLOCK_NESTING_DEPTH");
    }

    [Fact]
    public async Task DependencyGraph_StopsAtGlobalExpansionLimit()
    {
        var nested = JsonNode.Parse(BlockDocument(ElementAssetId, ElementVersionId, "Element"))!.AsObject();
        var nestedSlot = ((JsonArray)nested["slots"]!)[0]!.AsObject();
        nestedSlot["minItems"] = 0;
        nestedSlot["maxItems"] = 64;
        var nestedChildren = (JsonArray)nested["children"]!;
        var childTemplate = JsonNode.Parse(nestedChildren[0]!.ToJsonString())!.AsObject();
        for (var index = 1; index < 64; index++)
        {
            var child = JsonNode.Parse(childTemplate.ToJsonString())!.AsObject();
            child["order"] = (index + 1) * 10;
            nestedChildren.Add(child);
        }

        var root = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["display"] = new JsonObject { ["name"] = "Expansion Root", ["category"] = "Layout" },
            ["layout"] = new JsonObject { ["kind"] = "stack" },
            ["slots"] = new JsonArray(new JsonObject
            {
                ["id"] = "sections",
                ["allowedChildTypes"] = new JsonArray(JsonValue.Create("Block")),
                ["minItems"] = 1,
                ["maxItems"] = 64
            }),
            ["children"] = new JsonArray()
        };
        var rootChildren = (JsonArray)root["children"]!;
        for (var index = 0; index < 9; index++)
            rootChildren.Add(new JsonObject
            {
                ["slotId"] = "sections",
                ["order"] = index * 10,
                ["block"] = new JsonObject
                {
                    ["assetId"] = ChildAssetId.ToString(),
                    ["versionId"] = ChildVersionId.ToString()
                }
            });

        var store = new FakeAdminExperienceStore(
            new AdminAssetVersionRow { Id = ChildVersionId, AssetId = ChildAssetId, Status = AdminExperienceStatuses.Published, Document = nested.ToJsonString() },
            new AdminAssetVersionRow { Id = ElementVersionId, AssetId = ElementAssetId, Status = AdminExperienceStatuses.Published, Document = ElementDocument },
            new AdminAssetRow { Id = ChildAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Block, AssetKey = "nested" },
            new AdminAssetRow { Id = ElementAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Element, AssetKey = "button" });

        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(root.ToJsonString()), store, CancellationToken.None);

        Assert.Contains(issues, issue => issue.Code == "BLOCK_EXPANSION_LIMIT");
        Assert.Equal(1, issues.Count(issue => issue.Code == "BLOCK_EXPANSION_LIMIT"));
    }

    [Fact]
    public async Task DependencyGraph_RejectsIndirectCycle()
    {
        var nestedBlockDocument = BlockDocument(RootAssetId, RootVersionId, "Block");
        var store = new FakeAdminExperienceStore(
            new AdminAssetVersionRow { Id = RootVersionId, AssetId = RootAssetId, Status = AdminExperienceStatuses.Published, Document = BlockDocument(ChildAssetId, ChildVersionId, "Block") },
            new AdminAssetVersionRow { Id = ChildVersionId, AssetId = ChildAssetId, Status = AdminExperienceStatuses.Published, Document = nestedBlockDocument },
            new AdminAssetRow { Id = RootAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Block, AssetKey = "root-block" },
            new AdminAssetRow { Id = ChildAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Block, AssetKey = "child-block" });

        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(BlockDocument(ChildAssetId, ChildVersionId, "Block")), store, CancellationToken.None);

        Assert.Contains(issues, issue => issue.Code == "BLOCK_DEPENDENCY_CYCLE");
    }

    [Fact]
    public async Task DependencyGraph_AllowsRepeatedBlockVersionInSeparateBranches()
    {
        var leafDocument = BlockDocument(ElementAssetId, ElementVersionId, "Element");
        var rootDocument = """
        {
          "schemaVersion": 1,
          "display": { "name": "Root", "category": "Layout" },
          "layout": { "kind": "stack", "gapToken": "space-4" },
          "slots": [
            { "id": "left", "allowedChildTypes": ["Block"], "minItems": 1, "maxItems": 1 },
            { "id": "right", "allowedChildTypes": ["Block"], "minItems": 1, "maxItems": 1 }
          ],
          "children": [
            { "slotId": "left", "order": 1, "block": { "assetId": "33333333-3333-3333-3333-333333333333", "versionId": "44444444-4444-4444-4444-444444444444" } },
            { "slotId": "right", "order": 2, "block": { "assetId": "33333333-3333-3333-3333-333333333333", "versionId": "44444444-4444-4444-4444-444444444444" } }
          ]
        }
        """;
        var store = new FakeAdminExperienceStore(
            new AdminAssetVersionRow { Id = ChildVersionId, AssetId = ChildAssetId, Status = AdminExperienceStatuses.Published, Document = leafDocument },
            new AdminAssetVersionRow { Id = ElementVersionId, AssetId = ElementAssetId, Status = AdminExperienceStatuses.Published, Document = ElementDocument },
            new AdminAssetRow { Id = ChildAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Block, AssetKey = "reusable-block" },
            new AdminAssetRow { Id = ElementAssetId, OwnerId = "platform", AssetType = AdminExperienceAssetTypes.Element, AssetKey = "button" });

        var issues = await AdminExperienceBlockGraphValidator.ValidateAsync(
            "platform", RootVersionId, Json(rootDocument), store, CancellationToken.None);

        Assert.Empty(issues);
    }

    [Fact]
    public async Task BlockRetirement_IsBlockedUntilReferenceSafetyProtocolIsActive()
    {
        var harness = new AdminExperienceHarness();
        const string key = "safe-block";
        var block = Json("""
        {
          "schemaVersion": 1,
          "display": { "name": "Safe Block", "category": "Layout" },
          "layout": { "kind": "stack", "gapToken": "space-4" },
          "slots": [
            { "id": "content", "allowedChildTypes": ["Element", "Block"], "minItems": 0, "maxItems": 64 }
          ],
          "children": []
        }
        """);
        var versionId = await harness.PublishNewAsync(AdminExperienceAssetTypes.Block, key, block);
        var version = await harness.Store.FindVersionAsync(AdminExperienceFixtures.Owner, versionId, CancellationToken.None);
        Assert.NotNull(version);

        var result = await harness.Service.RetireAsync(
            harness.Administrator,
            AdminExperienceAssetTypes.Block,
            key,
            versionId,
            version!.Token,
            new LifecycleRequest(null, "retirement safety test"),
            CancellationToken.None);

        Assert.Equal(409, result.Status);
        Assert.Equal("REFERENCE_SAFETY_NOT_READY", result.Code);
    }

    [Fact]
    public void Block_RejectsDuplicateJsonObjectProperties()
    {
        var document = BlockDocument(ChildAssetId, ChildVersionId, "Element")
            .Replace("\"schemaVersion\": 1,", "\"schemaVersion\": 1, \"schemaVersion\": 1,", StringComparison.Ordinal);
        var result = AdminExperienceDocumentValidator.Validate(
            AdminExperienceAssetTypes.Block, "cta-block", Json(document), "CTA", "CTA block");

        Assert.Contains(result.Issues, issue => issue.Code == "DUPLICATE_PROPERTY");
    }

    [Fact]
    public void BlockNormalization_SortsChildrenByUniqueOrderDeterministically()
    {
        var document = JsonNode.Parse("""
        {
          "children": [
            { "order": 30, "id": "third" },
            { "order": 10, "id": "first" },
            { "order": 20, "id": "second" }
          ]
        }
        """)!.AsObject();

        AdminExperienceJson.NormalizeBlockChildren(document);

        var children = (JsonArray)document["children"]!;
        Assert.Equal(new[] { 10, 20, 30 }, children.Select(item => item!["order"]!.GetValue<int>()).ToArray());
        Assert.Equal(new[] { "first", "second", "third" }, children.Select(item => item!["id"]!.GetValue<string>()).ToArray());
    }

    [Fact]
    public void Block_RejectsDuplicateChildOrder()
    {
        var document = JsonNode.Parse(BlockDocument(ChildAssetId, ChildVersionId, "Element"))!.AsObject();
        var children = (JsonArray)document["children"]!;
        var second = JsonNode.Parse(children[0]!.ToJsonString())!;
        children.Add(second);
        var result = AdminExperienceDocumentValidator.Validate(
            AdminExperienceAssetTypes.Block, "cta-block", Json(document.ToJsonString()), "CTA", "CTA block");

        Assert.Contains(result.Issues, issue => issue.Code == "BLOCK_ORDER_DUPLICATE");
    }

    [Fact]
    public void Block_RejectsChildOrderOutsideContractRange()
    {
        var document = BlockDocument(ChildAssetId, ChildVersionId, "Element")
            .Replace("\"order\": 10", "\"order\": 100001", StringComparison.Ordinal);
        var result = AdminExperienceDocumentValidator.Validate(
            AdminExperienceAssetTypes.Block, "cta-block", Json(document), "CTA", "CTA block");

        Assert.Contains(result.Issues, issue => issue.Code == "BLOCK_CHILD_ORDER_INVALID");
    }

    [Fact]
    public void Block_RejectsUppercaseSlotIdentifier()
    {
        var document = BlockDocument(ChildAssetId, ChildVersionId, "Element")
            .Replace("\"content\"", "\"Content\"", StringComparison.Ordinal);
        var result = AdminExperienceDocumentValidator.Validate(
            AdminExperienceAssetTypes.Block, "cta-block", Json(document), "CTA", "CTA block");

        Assert.Contains(result.Issues, issue => issue.Code == "BLOCK_SLOT_ID_INVALID");
    }

    [Fact]
    public void ElementDefaults_RejectNullForRequiredPropertyEvenWhenSchemaAllowsNull()
    {
        using var element = JsonDocument.Parse("""
        { "properties": { "type": "object", "properties": { "requiredValue": { "type": "null" } }, "required": ["requiredValue"] } }
        """);
        using var defaults = JsonDocument.Parse("""{ "requiredValue": null }""");

        var issues = AdminExperienceDocumentValidator.ValidateElementPropertyDefaults(
            element.RootElement, defaults.RootElement, "children[0].propertyDefaults");

        Assert.Contains(issues, issue => issue.Code == "ELEMENT_DEFAULT_REQUIRED_NULL");
    }

    [Fact]
    public void Element_RejectsInvalidSchemaDefaultValue()
    {
        var document = ElementDocument.Replace(
            "\"content\": { \"type\": \"string\", \"minLength\": 1, \"maxLength\": 120 }",
            "\"content\": { \"type\": \"string\", \"minLength\": 1, \"maxLength\": 120, \"default\": 42 }",
            StringComparison.Ordinal);
        var result = AdminExperienceDocumentValidator.Validate(
            AdminExperienceAssetTypes.Element, "studio-button", Json(document), "Button", "Button element");

        Assert.Contains(result.Issues, issue => issue.Code == "ELEMENT_DEFAULT_TYPE");
    }

    [Fact]
    public void Element_RejectsRequiredPropertyNotDeclaredInSchema()
    {
        var document = ElementDocument.Replace(
            "\"required\": [\"content\"]",
            "\"required\": [\"missing\"]",
            StringComparison.Ordinal);
        var result = AdminExperienceDocumentValidator.Validate(
            AdminExperienceAssetTypes.Element, "studio-button", Json(document), "Button", "Button element");

        Assert.Contains(result.Issues, issue => issue.Code == "PROPERTY_SCHEMA_REQUIRED_UNKNOWN");
    }

    [Fact]
    public void Element_RejectsInvertedPropertySchemaBoundsAndDuplicateEnumValues()
    {
        var document = ElementDocument
            .Replace("\"minLength\": 1, \"maxLength\": 120", "\"minLength\": 5, \"maxLength\": 1", StringComparison.Ordinal)
            .Replace("\"enum\": [\"sm\", \"md\", \"lg\"]", "\"enum\": [\"sm\", \"md\", \"md\"]", StringComparison.Ordinal);
        var result = AdminExperienceDocumentValidator.Validate(
            AdminExperienceAssetTypes.Element, "studio-button", Json(document), "Button", "Button element");

        Assert.Contains(result.Issues, issue => issue.Code == "PROPERTY_SCHEMA_BOUNDS_INVERTED");
        Assert.Contains(result.Issues, issue => issue.Code == "PROPERTY_SCHEMA_ENUM_DUPLICATE");
    }

    private static JsonElement Json(string value) => JsonDocument.Parse(value).RootElement.Clone();

    private static string ElementDocument => """
    {
      "schemaVersion": 1,
      "exportId": "eaos.ui.Button",
      "display": { "name": "Button", "category": "Actions" },
      "compatibility": { "uiPackage": "@eaos/ui", "runtimeMin": "1.0.0", "runtimeMaxMajor": 1 },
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
    """;

    private static string BlockDocument(Guid assetId, Guid versionId, string childType) => $$"""
    {
      "schemaVersion": 1,
      "display": { "name": "Call to Action", "category": "Marketing" },
      "layout": { "kind": "stack", "gapToken": "space-4", "responsive": { "small": "stack", "large": "row" } },
      "slots": [
        { "id": "content", "allowedChildTypes": ["{{childType}}"], "minItems": 1, "maxItems": 4 }
      ],
      "children": [
        { "slotId": "content", "order": 10, "{{childType.ToLowerInvariant()}}": { "assetId": "{{assetId}}", "versionId": "{{versionId}}" }, "propertyDefaults": {} }
      ]
    }
    """;

    private sealed class FakeAdminExperienceStore : IAdminExperienceStore
    {
        private readonly AdminAssetVersionRow[] versions;
        private readonly AdminAssetRow[] assets;

        public FakeAdminExperienceStore(params object[] records)
        {
            versions = records.OfType<AdminAssetVersionRow>().ToArray();
            foreach (var version in versions)
                if (string.IsNullOrWhiteSpace(version.Checksum))
                    version.Checksum = AdminExperienceJson.Sha256Hex(version.Document);
            assets = records.OfType<AdminAssetRow>().ToArray();
        }

        public bool DatabaseConfigured => true;
        public int ListAssetsCallCount { get; private set; }
        public Task<AdminAssetRow?> FindAssetAsync(string ownerId, string assetType, string assetKey, CancellationToken cancellationToken)
            => Task.FromResult(assets.FirstOrDefault(item => item.OwnerId == ownerId && item.AssetType == assetType && item.AssetKey == assetKey));
        public Task<IReadOnlyList<AdminAssetRow>> ListAssetsAsync(string ownerId, string? assetType, CancellationToken cancellationToken)
        {
            ListAssetsCallCount++;
            return Task.FromResult<IReadOnlyList<AdminAssetRow>>(assets.Where(item => item.OwnerId == ownerId && (assetType is null || item.AssetType == assetType)).ToArray());
        }
        public Task<IReadOnlyList<AdminAssetVersionRow>> ListVersionsAsync(string ownerId, IReadOnlyCollection<Guid> assetIds, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<AdminAssetVersionRow>>(versions.Where(item => assetIds.Contains(item.AssetId)).ToArray());
        public Task<AdminAssetVersionRow?> FindVersionAsync(string ownerId, Guid versionId, CancellationToken cancellationToken)
            => Task.FromResult(versions.FirstOrDefault(item => item.Id == versionId && assets.Any(asset => asset.OwnerId == ownerId && asset.Id == item.AssetId)));
        public Task<IReadOnlyList<AdminAssetVersionRow>> ListOpenDraftsAsync(string ownerId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AdminApplicationPolicyRow?> FindPolicyAsync(string ownerId, string applicationCode, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<AdminApplicationPolicyRow>> ListPoliciesAsync(string ownerId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<(IReadOnlyList<AdminExperienceAuditRow> Items, int Total)> ReadAuditsAsync(string ownerId, AdminExperienceAuditQuery query, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> CommitAsync(string ownerId, AdminExperienceChange change, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AppendAuditAsync(AdminExperienceAuditRow audit, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
