using EAOS.Contracts.Metadata;

namespace EAOS.Contracts.Tests;

public sealed class MetadataFormListPayloadTests
{
    [Fact]
    public void Form_payload_resolves_entity_and_field_references()
    {
        var entity = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        var form = FormRecord();
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(entity, form));

        Assert.True(result.IsValid, string.Join("; ", result.Diagnostics.Select(item => item.Path + ": " + item.Message)));
    }

    [Fact]
    public void List_table_payload_resolves_columns_and_default_sort()
    {
        var entity = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        var list = ListRecord();
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(entity, list));

        Assert.True(result.IsValid, string.Join("; ", result.Diagnostics.Select(item => item.Path + ": " + item.Message)));
    }

    [Fact]
    public void Form_rejects_unresolved_or_wrong_category_field_references()
    {
        var entity = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        var form = FormRecord();
        form.Form!.Sections![0].Fields = [MetadataSamples.Reference("missing-field", MetadataCategory.Field, payload: true)];

        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(entity, form));

        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.UnresolvedReference);
    }

    [Fact]
    public void List_table_rejects_non_sortable_default_sort_and_invalid_page_size()
    {
        var entity = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        var list = ListRecord();
        list.ListTable!.Columns![0].Sortable = false;
        list.ListTable.PageSize = 500;

        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(entity, list));

        Assert.Contains(result.Diagnostics, item => item.Path == "listTable.defaultSortField");
        Assert.Contains(result.Diagnostics, item => item.Path == "listTable.pageSize");
    }

    [Fact]
    public void A_definition_cannot_mix_entity_and_form_payloads()
    {
        var entity = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        entity.Form = FormRecord().Form;

        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(entity));

        Assert.Contains(result.Diagnostics, item =>
            item.Code == MetadataDiagnosticCode.InvalidCategory &&
            item.Path == "payload");
    }

    private static MetadataDefinitionRecord FormRecord() => new()
    {
        Id = MetadataDefinitionId.Parse("invoice-form"),
        Owner = DefinitionOwner.ForPlugin(MetadataSamples.Plugin),
        Scope = MetadataScope.PluginBase,
        Namespace = MetadataSamples.Namespace,
        OwningPlugin = MetadataSamples.Plugin,
        SchemaVersion = MetadataSamples.Schema,
        DefinitionVersion = MetadataSamples.DefinitionVersion,
        Category = MetadataCategory.Form,
        Form = new FormPayload
        {
            Entity = MetadataSamples.Reference("invoice-definition", MetadataCategory.Entity, payload: true),
            Sections =
            [
                new FormSectionDeclaration
                {
                    Id = "general",
                    Label = "General",
                    Order = 0,
                    Fields = [MetadataSamples.Reference("amount-field", MetadataCategory.Field, payload: true)],
                    ActionIds = []
                }
            ]
        }
    };

    private static MetadataDefinitionRecord ListRecord() => new()
    {
        Id = MetadataDefinitionId.Parse("invoice-list"),
        Owner = DefinitionOwner.ForPlugin(MetadataSamples.Plugin),
        Scope = MetadataScope.PluginBase,
        Namespace = MetadataSamples.Namespace,
        OwningPlugin = MetadataSamples.Plugin,
        SchemaVersion = MetadataSamples.Schema,
        DefinitionVersion = MetadataSamples.DefinitionVersion,
        Category = MetadataCategory.ListTable,
        ListTable = new ListTablePayload
        {
            Entity = MetadataSamples.Reference("invoice-definition", MetadataCategory.Entity, payload: true),
            Columns =
            [
                new ListColumnDeclaration
                {
                    Field = MetadataSamples.Reference("amount-field", MetadataCategory.Field, payload: true),
                    Order = 0,
                    Sortable = true,
                    Searchable = true,
                    Filterable = true
                }
            ],
            AvailableColumns = [MetadataSamples.Reference("amount-field", MetadataCategory.Field, payload: true)],
            DefaultSortField = MetadataSamples.Reference("amount-field", MetadataCategory.Field, payload: true),
            DefaultDirection = "asc",
            PrimaryField = MetadataSamples.Reference("amount-field", MetadataCategory.Field, payload: true),
            Search = true,
            Filter = true,
            PageSize = 25,
            AllowCreate = true,
            AllowView = true,
            AllowEdit = true,
            AllowDelete = false,
            AllowClone = false,
            RowActions = [],
            BulkActions = []
        }
    };
}
