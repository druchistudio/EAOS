using System.Text.Json;

namespace EAOS.DruChi.Studio.Domain;

public sealed record WebsiteSection
{
    private WebsiteSection(Guid id, Guid pageId, string sectionType, string schemaId, int schemaVersion, int sortOrder, string contentJson)
    {
        Id = id;
        PageId = pageId;
        SectionType = sectionType;
        SchemaId = schemaId;
        SchemaVersion = schemaVersion;
        SortOrder = sortOrder;
        ContentJson = contentJson;
    }

    public Guid Id { get; }
    public Guid PageId { get; }
    public string SectionType { get; }
    public string SchemaId { get; }
    public int SchemaVersion { get; }
    public int SortOrder { get; }
    public string ContentJson { get; }

    public static WebsiteSection Create(Guid id, Guid pageId, string sectionType, string schemaId, int schemaVersion, int sortOrder, string contentJson)
    {
        if (id == Guid.Empty || pageId == Guid.Empty) throw new StudioDomainException("section-identity-required", "Section and page identifiers are required.");
        sectionType = Required(sectionType, "section-type-required", "A section type is required.");
        schemaId = Required(schemaId, "content-schema-required", "A content schema identifier is required.");
        if (sectionType.Length > 100 || schemaId.Length > 160) throw new StudioDomainException("section-schema-identity-invalid", "Section type or schema identifier exceeds its supported length.");
        if (schemaVersion < 1) throw new StudioDomainException("content-schema-version-invalid", "Content schema version must be positive.");
        if (sortOrder < 0) throw new StudioDomainException("section-sort-order-invalid", "Section sort order cannot be negative.");
        contentJson = ValidateJsonObject(contentJson);
        // The composition marker is opt-in. Legacy Section JSON remains unchanged;
        // marked v1 composition is validated and unsupported versions fail closed.
        _ = StudioCompositionDocument.ParseSectionContent(contentJson);
        return new WebsiteSection(id, pageId, sectionType, schemaId, schemaVersion, sortOrder, contentJson);
    }

    private static string ValidateJsonObject(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new StudioDomainException("section-content-required", "Section content is required.");
        try
        {
            using var document = JsonDocument.Parse(value);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw new StudioDomainException("section-content-object-required", "Section content must be a JSON object.");
            return document.RootElement.GetRawText();
        }
        catch (JsonException)
        {
            throw new StudioDomainException("section-content-json-invalid", "Section content must contain valid JSON.");
        }
    }

    private static string Required(string value, string code, string message)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new StudioDomainException(code, message);
        return value.Trim();
    }
}

public sealed record CatalogReference(string CatalogId, int Version)
{
    public static CatalogReference Create(string catalogId, int version)
    {
        if (string.IsNullOrWhiteSpace(catalogId)) throw new StudioDomainException("catalog-id-required", "A catalog identifier is required.");
        if (version < 1) throw new StudioDomainException("catalog-version-invalid", "Catalog version must be positive.");
        return new CatalogReference(catalogId.Trim(), version);
    }
}

public sealed record SectionComposition(
    Guid SectionId,
    CatalogReference? VisualTreatment,
    CatalogReference? InteractionPreset);
