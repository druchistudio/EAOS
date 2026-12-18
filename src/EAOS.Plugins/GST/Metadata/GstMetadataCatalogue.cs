using System.Reflection;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;

namespace EAOS.Plugins.GST;

public static class GstMetadataCatalogue
{
    private static readonly PluginId Plugin = PluginId.Parse(GstPlugin.Id);
    private static readonly MetadataNamespace Namespace = PluginMetadataNamespace.Derive(Plugin);
    private static readonly MetadataSchemaVersion Schema = MetadataSchemaVersion.Parse("1.0.0");
    private static readonly MetadataDefinitionVersion DefinitionVersion = MetadataDefinitionVersion.Parse("1.0.0");
    private static readonly DefinitionOwner Owner = DefinitionOwner.ForPlugin(Plugin);

    public static IReadOnlyDictionary<string, Type> Models { get; } = new Dictionary<string, Type>(StringComparer.Ordinal)
    {
        ["gst-legal-entity-profile"] = typeof(GstLegalEntityProfile),
        ["gst-registration"] = typeof(GstRegistration),
        ["gst-application-registration"] = typeof(GstApplicationRegistration),
        ["gst-configuration"] = typeof(GstConfiguration),
        ["gst-automation-settings"] = typeof(GstAutomationSettings),
        ["gst-registration-series"] = typeof(GstRegistrationSeries),
        ["gst-business-address-snapshot"] = typeof(GstBusinessAddressSnapshot),
        ["gst-hsn-sac-code"] = typeof(GstHsnSacCode),
        ["gst-classification-attribute"] = typeof(GstClassificationAttribute),
        ["gst-notification"] = typeof(GstNotification),
        ["gst-tax-rule-set"] = typeof(GstTaxRuleSet),
        ["gst-tax-rule"] = typeof(GstTaxRule),
        ["gst-tax-rate-component"] = typeof(GstTaxRateComponent),
        ["gst-tax-condition"] = typeof(GstTaxCondition),
        ["gst-tax-boundary"] = typeof(GstTaxBoundary),
        ["gst-tax-determination-result"] = typeof(GstTaxDeterminationResult),
        ["gst-tax-document-snapshot"] = typeof(GstTaxDocumentSnapshot),
        ["gst-tax-line-snapshot"] = typeof(GstTaxLineSnapshot),
        ["gst-charge-allocation"] = typeof(GstChargeAllocation),
        ["gst-compliance-document"] = typeof(GstComplianceDocument),
        ["gst-einvoice-record"] = typeof(GstEInvoiceRecord),
        ["gst-eway-bill-record"] = typeof(GstEWayBillRecord),
        ["gst-compliance-batch"] = typeof(GstComplianceBatch),
        ["gst-compliance-batch-item"] = typeof(GstComplianceBatchItem),
        ["gst-provider-job"] = typeof(GstProviderJob),
        ["gst-provider-attempt"] = typeof(GstProviderAttempt),
        ["gst-provider-callback"] = typeof(GstProviderCallback),
        ["gst-statutory-cancellation"] = typeof(GstStatutoryCancellation),
        ["gst-compliance-audit"] = typeof(GstComplianceAudit),
        ["gst-input-tax-credit-entry"] = typeof(GstInputTaxCreditEntry),
        ["gst-itc-eligibility-assessment"] = typeof(GstItcEligibilityAssessment),
        ["gst-capital-itc-assessment"] = typeof(GstCapitalItcAssessment),
        ["gst-reverse-charge-entry"] = typeof(GstReverseChargeEntry),
        ["gst-tax-period"] = typeof(GstTaxPeriod),
        ["gst-return-workpaper"] = typeof(GstReturnWorkpaper),
        ["gst-return-line"] = typeof(GstReturnLine),
        ["gst-return-submission"] = typeof(GstReturnSubmission),
        ["gst-external-statement-import"] = typeof(GstExternalStatementImport),
        ["gst-reconciliation-run"] = typeof(GstReconciliationRun),
        ["gst-reconciliation-item"] = typeof(GstReconciliationItem),
        ["gst-reconciliation-adjustment"] = typeof(GstReconciliationAdjustment),
        ["gst-route-distance"] = typeof(GstRouteDistance)
    };

    public static MetadataDefinitionSet Create()
    {
        var definitions = new List<MetadataDefinitionRecord>();
        foreach (var permission in Permissions)
            definitions.Add(Permission(permission));
        foreach (var entity in Entities())
            definitions.Add(Entity(entity));
        return new MetadataDefinitionSet
        {
            Scope = MetadataScope.PluginBase,
            PluginSetOwner = Plugin,
            DeclaredNamespaces = [Namespace],
            Definitions = definitions,
            PluginSchemaCompatibility = new MetadataSchemaCompatibility(SemanticVersionRange.Parse("^1.0.0"))
        };
    }

    public static IReadOnlyList<string> AlignmentGaps()
    {
        var gaps = new List<string>();
        foreach (var definition in Create().Definitions)
        {
            if (definition.Entity is null)
                continue;
            var entityId = definition.Entity.Id.Value;
            if (!Models.TryGetValue(entityId, out var model))
            {
                gaps.Add(entityId + " has no model");
                continue;
            }

            foreach (var field in definition.Entity.Fields ?? [])
            {
                var property = model.GetProperty(PropertyName(field.Id.Value), BindingFlags.Instance | BindingFlags.Public);
                if (property is null)
                {
                    gaps.Add(entityId + "." + field.Id.Value);
                    continue;
                }

                if (!TypeMatches(property.PropertyType, field.DataType))
                    gaps.Add(entityId + "." + field.Id.Value + " type " + property.PropertyType.Name + " vs " + field.DataType);
            }
        }

        return gaps;
    }

    public static string PropertyName(string fieldId)
    {
        if (fieldId == "record-id")
            return "Id";
        var parts = fieldId.Split('-', StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(parts.Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
    }

    private static bool TypeMatches(Type propertyType, MetadataFieldType dataType)
    {
        var type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
        return dataType switch
        {
            MetadataFieldType.Text or MetadataFieldType.Identifier => type == typeof(string),
            MetadataFieldType.Integer => type == typeof(int) || type == typeof(long),
            MetadataFieldType.Decimal => type == typeof(decimal),
            MetadataFieldType.Boolean => type == typeof(bool),
            MetadataFieldType.Date => type == typeof(DateOnly),
            MetadataFieldType.DateTime => type == typeof(DateTimeOffset),
            _ => false
        };
    }

    private static readonly string[] Permissions =
    [
        "gst-permission-registration-view",
        "gst-permission-registration-manage",
        "gst-permission-tax-rules-view",
        "gst-permission-tax-rules-manage",
        "gst-permission-compliance-view",
        "gst-permission-itc-view",
        "gst-permission-itc-manage",
        "gst-permission-return-prepare",
        "gst-permission-reconciliation-view",
        "gst-permission-audit-view"
    ];

    private static MetadataDefinitionRecord Permission(string id) => new()
    {
        Id = MetadataDefinitionId.Parse(id),
        Owner = Owner,
        Scope = MetadataScope.PluginBase,
        Namespace = Namespace,
        OwningPlugin = Plugin,
        SchemaVersion = Schema,
        DefinitionVersion = DefinitionVersion,
        Category = MetadataCategory.Permission
    };

    private static MetadataDefinitionRecord Entity(EntitySpec spec)
    {
        var fields = Common().Concat(spec.Fields).Select(field => Field(spec.Id, field)).ToArray();
        var relationships = Relationships.Where(item => item.Child == spec.Id).Select(Relationship).ToArray();
        return new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse(spec.Id),
            Owner = Owner,
            Scope = MetadataScope.PluginBase,
            Namespace = Namespace,
            OwningPlugin = Plugin,
            SchemaVersion = Schema,
            DefinitionVersion = DefinitionVersion,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse(spec.Id),
                Name = spec.Name,
                Description = spec.Description,
                OwningPlugin = Plugin,
                SchemaVersion = Schema,
                DefinitionVersion = DefinitionVersion,
                Fields = fields,
                Relationships = relationships,
                Lookups = [],
                Validations = [],
                Calculations = [],
                Permissions = spec.Permissions.Select(PermissionReference).ToArray(),
                PresentationDeclarations = [spec.Name]
            }
        };
    }

    private static FieldPayload Field(string entityId, FieldSpec spec)
    {
        var type = spec.Kind switch
        {
            "id" => MetadataFieldType.Identifier,
            "text" => MetadataFieldType.Text,
            "date" => MetadataFieldType.Date,
            "time" => MetadataFieldType.DateTime,
            "bool" => MetadataFieldType.Boolean,
            "int" or "long" => MetadataFieldType.Integer,
            "money" or "rate" or "distance" => MetadataFieldType.Decimal,
            _ => throw new InvalidOperationException("Unknown GST metadata kind " + spec.Kind)
        };
        NumericFieldDeclaration? numeric = type == MetadataFieldType.Decimal
            ? NumericFieldDeclaration.Create(
                MetadataFieldType.Decimal,
                spec.Kind == "money" ? 18 : 9,
                spec.Kind switch { "money" => 2, "rate" => 4, _ => 3 })
            : null;
        return new FieldPayload
        {
            DeclarationId = MetadataDefinitionId.Parse(entityId + "-field-" + spec.Id),
            Id = FieldId.Parse(spec.Id),
            DisplayLabel = PropertyName(spec.Id),
            DataType = type,
            Required = spec.Required,
            Nullable = !spec.Required,
            Financial = spec.Kind == "money",
            Numeric = numeric,
            DefaultDeclaration = spec.Default
        };
    }

    private static RelationshipPayload Relationship(RelationSpec spec) => new()
    {
        DeclarationId = MetadataDefinitionId.Parse(spec.Child + "-rel-" + spec.Name),
        Id = RelationshipId.Parse(spec.Name),
        SourceEntity = Reference(spec.Child, MetadataCategory.Entity),
        SourceField = Reference(spec.Child + "-field-" + spec.Field, MetadataCategory.Field),
        TargetEntity = Reference(spec.Parent, MetadataCategory.Entity),
        TargetField = Reference(spec.Parent + "-field-record-id", MetadataCategory.Field),
        Cardinality = RelationshipCardinality.ManyToOne,
        Ownership = RelationshipOwnership.TargetOwnsSource,
        ParentChild = true,
        OnDelete = RelationshipReferentialAction.Restrict,
        OnUpdate = RelationshipReferentialAction.NoAction
    };

    private static MetadataReference Reference(string declarationId, MetadataCategory category) => new()
    {
        DeclarationId = MetadataDefinitionId.Parse(declarationId),
        ExpectedCategory = category,
        Owner = Owner,
        Namespace = Namespace,
        RequiresPayload = category is MetadataCategory.Entity or MetadataCategory.Field
    };

    private static MetadataReference PermissionReference(string id) => new()
    {
        DeclarationId = MetadataDefinitionId.Parse(id),
        ExpectedCategory = MetadataCategory.Permission,
        Owner = Owner,
        Namespace = Namespace,
        RequiresPayload = false
    };

    private static FieldSpec[] Common() =>
    [
        new("record-id", "id", true),
        new("tenant-id", "id", true),
        new("application-instance-id", "id", false),
        new("created-at-utc", "time", true),
        new("created-by", "text", true),
        new("updated-at-utc", "time", true),
        new("updated-by", "text", true),
        new("version", "int", true)
    ];

    private static IEnumerable<EntitySpec> Entities()
    {
        yield return Entity("gst-legal-entity-profile", "GST legal entity profile", "GST attributes for an existing legal-entity reference.", ["gst-permission-registration-view"],
            F("legal-entity-reference", "id"), F("legal-name", "text"), F("pan-reference", "text", false), F("entity-status", "text"));
        yield return Entity("gst-registration", "GST registration", "GSTIN registration for a legal entity and state.", ["gst-permission-registration-view", "gst-permission-registration-manage"],
            F("legal-entity-reference", "id"), F("gstin", "text"), F("state-code", "text"), F("registration-type", "text"), F("status", "text"), F("effective-from", "date"), F("effective-to", "date", false), F("principal-place-reference", "id", false), F("enable-einvoice", "bool", true, "false"), F("enable-eway-bill", "bool", true, "false"));
        yield return Entity("gst-application-registration", "GST application registration", "Effective-dated map from an application instance to a GST registration.", ["gst-permission-registration-view", "gst-permission-registration-manage"],
            F("gst-registration-id", "id"), F("application-id", "id"), F("effective-from", "date"), F("effective-to", "date", false), F("enabled", "bool"));
        yield return Entity("gst-configuration", "GST configuration", "Registration currency and rounding configuration.", ["gst-permission-registration-view", "gst-permission-registration-manage"],
            F("gst-registration-id", "id"), F("currency-code", "text"), F("rounding-scale", "int"), F("rounding-policy", "text"), F("place-of-supply-policy", "text", false));
        yield return Entity("gst-automation-settings", "GST automation settings", "Independent e-invoice and e-way bill automation switches. Both default to false.", ["gst-permission-registration-manage"],
            F("gst-registration-id", "id"), F("auto-generate-einvoice", "bool", true, "false"), F("auto-generate-eway-bill", "bool", true, "false"));
        yield return Entity("gst-registration-series", "GST registration series", "Document series mapped to a GST registration.", ["gst-permission-registration-view"],
            F("gst-registration-id", "id"), F("document-type", "text"), F("series-code", "text"), F("effective-from", "date"), F("effective-to", "date", false));
        yield return Entity("gst-business-address-snapshot", "GST address snapshot", "Transaction-time address facts. The application owns the address master.", ["gst-permission-compliance-view"],
            F("gst-registration-id", "id", false), F("source-address-reference", "id"), F("address-lines", "text"), F("city", "text"), F("district", "text", false), F("state-code", "text"), F("pin-code", "text"), F("country-code", "text"), F("gstin", "text", false), F("contact", "text", false), F("captured-at-utc", "time"), F("category", "text"));
        yield return Entity("gst-hsn-sac-code", "HSN SAC code", "Goods HSN or services SAC classification reference.", ["gst-permission-tax-rules-view"],
            F("code", "text"), F("classification-type", "text"), F("description", "text"), F("parent-code", "text", false), F("effective-from", "date"), F("effective-to", "date", false), F("is-active", "bool"));
        yield return Entity("gst-classification-attribute", "GST classification attribute", "Additional classification facts for an HSN or SAC code.", ["gst-permission-tax-rules-view"],
            F("hsn-sac-id", "id"), F("attribute-key", "text"), F("attribute-value", "text"), F("effective-from", "date"), F("effective-to", "date", false));
        yield return Entity("gst-notification", "GST notification", "Statutory notification reference and verification state.", ["gst-permission-tax-rules-view", "gst-permission-tax-rules-manage"],
            F("authority", "text"), F("reference-number", "text"), F("published-on", "date", false), F("effective-from", "date"), F("effective-to", "date", false), F("source-reference", "text"), F("verification-state", "text"));
        yield return Entity("gst-tax-rule-set", "GST tax rule set", "Effective-dated verified rule collection for one registration.", ["gst-permission-tax-rules-view", "gst-permission-tax-rules-manage"],
            F("gst-registration-id", "id"), F("jurisdiction", "text"), F("version-number", "int"), F("effective-from", "date"), F("effective-to", "date", false), F("notification-id", "id", false), F("publication-state", "text"), F("verification-state", "text"), F("source-reference", "text"));
        yield return Entity("gst-tax-rule", "GST tax rule", "Deterministic tax decision rule.", ["gst-permission-tax-rules-view", "gst-permission-tax-rules-manage"],
            F("rule-set-id", "id"), F("priority", "int"), F("tax-treatment", "text"), F("supply-scope", "text"), F("hsn-sac-code", "text", false), F("supply-category", "text", false), F("recipient-type", "text", false), F("rate-period", "text", false), F("effective-from", "date"), F("effective-to", "date", false), F("source-reference", "text"));
        yield return Entity("gst-tax-rate-component", "GST tax rate component", "Explicit CGST, SGST, UTGST, IGST, or cess component.", ["gst-permission-tax-rules-view"],
            F("rule-id", "id"), F("component-type", "text"), F("rate-percent", "rate"), F("calculation-basis", "text"), F("effective-from", "date"), F("effective-to", "date", false));
        yield return Entity("gst-tax-condition", "GST tax condition", "Ordered condition for a tax rule.", ["gst-permission-tax-rules-view"],
            F("rule-id", "id"), F("attribute-key", "text", false), F("comparison-operator", "text", false), F("comparison-value", "text", false), F("value-basis", "text", false), F("value-timing", "text", false), F("evaluation-order", "int"));
        yield return Entity("gst-tax-boundary", "GST tax boundary", "Explicit threshold operator, basis, timing, and currency.", ["gst-permission-tax-rules-view"],
            F("condition-id", "id"), F("lower-amount", "money"), F("upper-amount", "money", false), F("currency-code", "text"), F("comparison-operator", "text"), F("lower-inclusive", "bool"), F("upper-inclusive", "bool"), F("value-basis", "text"), F("value-timing", "text"), F("rounding-scale", "int"));
        yield return Entity("gst-tax-determination-result", "GST tax determination", "Explainable tax determination outcome.", ["gst-permission-tax-rules-view"],
            F("gst-registration-id", "id", false), F("source-document-type", "text", false), F("source-document-id", "id", false), F("source-document-version", "long"), F("outcome", "text"), F("rule-id", "id", false), F("rule-set-version", "int", false), F("tax-treatment", "text", false), F("explanation", "text"), F("correlation-id", "id"));
        yield return Entity("gst-tax-document-snapshot", "GST tax document snapshot", "Immutable document tax snapshot.", ["gst-permission-compliance-view"],
            F("gst-registration-id", "id", false), F("compliance-document-id", "id", false), F("source-document-type", "text"), F("source-document-id", "id"), F("source-document-version", "long"), F("rule-id", "id", false), F("rule-set-version", "int", false), F("source-reference", "text", false), F("hsn-sac-code", "text", false), F("taxable-value", "money"), F("gross-amount", "money"), F("rounding-delta", "money"), F("engine-version", "text"), F("currency-code", "text"), F("determination-outcome", "text"));
        yield return Entity("gst-tax-line-snapshot", "GST tax line snapshot", "Immutable line tax snapshot.", ["gst-permission-compliance-view"],
            F("document-snapshot-id", "id"), F("source-line-id", "id"), F("hsn-sac-code", "text", false), F("taxable-value", "money"), F("gross-amount", "money"));
        yield return Entity("gst-charge-allocation", "GST charge allocation", "Allocation of an incidental charge.", ["gst-permission-compliance-view"],
            F("document-snapshot-id", "id"), F("charge-type", "text"), F("amount", "money"), F("allocation-method", "text"), F("treatment", "text"));
        yield return Entity("gst-compliance-document", "GST compliance document", "Link from a source document to GST processing state.", ["gst-permission-compliance-view"],
            F("gst-registration-id", "id"), F("source-system", "text"), F("source-application", "text"), F("source-document-type", "text"), F("source-document-id", "id"), F("source-document-version", "long"), F("processing-state", "text"), F("correlation-id", "id"));
        yield return Entity("gst-einvoice-record", "GST e-invoice record", "IRN and signed-invoice references.", ["gst-permission-compliance-view"],
            F("compliance-document-id", "id"), F("irn", "text", false), F("acknowledgement-number", "text", false), F("signed-invoice-reference", "text", false), F("provider-response-reference", "text", false), F("status", "text"));
        yield return Entity("gst-eway-bill-record", "GST e-way bill record", "E-way bill number and validity.", ["gst-permission-compliance-view"],
            F("compliance-document-id", "id"), F("eway-bill-number", "text", false), F("valid-until", "time", false), F("vehicle-number", "text", false), F("transporter-reference", "text", false), F("status", "text"));
        yield return Entity("gst-compliance-batch", "GST compliance batch", "Durable manual batch of compliance work.", ["gst-permission-compliance-view"],
            F("gst-registration-id", "id"), F("operation", "text"), F("state", "text"), F("idempotency-key", "text"), F("correlation-id", "id"));
        yield return Entity("gst-compliance-batch-item", "GST compliance batch item", "One source document in a compliance batch.", ["gst-permission-compliance-view"],
            F("batch-id", "id"), F("source-document-id", "id"), F("source-document-version", "long"), F("outcome", "text"));
        yield return Entity("gst-provider-job", "GST provider job", "Server-side provider operation.", ["gst-permission-compliance-view"],
            F("batch-item-id", "id", false), F("gst-registration-id", "id"), F("operation", "text"), F("state", "text"), F("idempotency-key", "text"), F("correlation-id", "id"));
        yield return Entity("gst-provider-attempt", "GST provider attempt", "One provider attempt and its normalized reference.", ["gst-permission-compliance-view"],
            F("job-id", "id"), F("attempt-number", "int"), F("outcome", "text"), F("response-reference", "text", false));
        yield return Entity("gst-provider-callback", "GST provider callback", "Verified provider callback reference.", ["gst-permission-compliance-view"],
            F("job-id", "id"), F("verification-state", "text"), F("response-reference", "text", false));
        yield return Entity("gst-statutory-cancellation", "GST statutory cancellation", "Cancellation request and result.", ["gst-permission-compliance-view"],
            F("compliance-document-id", "id"), F("status", "text"), F("reason", "text"));
        yield return Entity("gst-compliance-audit", "GST compliance audit", "Append-only compliance audit entry.", ["gst-permission-audit-view"],
            F("gst-registration-id", "id", false), F("action", "text"), F("actor", "text"), F("source-reference", "text", false), F("correlation-id", "id"), F("detail", "text"));
        yield return Entity("gst-input-tax-credit-entry", "GST input tax credit", "ITC amount for a source document.", ["gst-permission-itc-view", "gst-permission-itc-manage"],
            F("gst-registration-id", "id"), F("source-document-id", "id"), F("component-type", "text"), F("amount", "money"), F("status", "text"));
        yield return Entity("gst-itc-eligibility-assessment", "GST ITC eligibility", "Eligibility outcome and rule reference.", ["gst-permission-itc-view"],
            F("entry-id", "id"), F("outcome", "text"), F("rule-reference", "text", false), F("evidence-reference", "text", false));
        yield return Entity("gst-capital-itc-assessment", "GST capital ITC assessment", "Capital goods or services ITC outcome.", ["gst-permission-itc-view"],
            F("gst-registration-id", "id"), F("source-document-id", "id"), F("outcome", "text"), F("formula-reference", "text", false));
        yield return Entity("gst-reverse-charge-entry", "GST reverse charge", "RCM liability and related ITC state.", ["gst-permission-itc-view"],
            F("gst-registration-id", "id"), F("source-document-id", "id"), F("liability-amount", "money"), F("itc-state", "text"));
        yield return Entity("gst-tax-period", "GST tax period", "Return period for a registration.", ["gst-permission-return-prepare"],
            F("gst-registration-id", "id"), F("period-start", "date"), F("period-end", "date"), F("return-type", "text"), F("status", "text"));
        yield return Entity("gst-return-workpaper", "GST return workpaper", "Prepared return snapshot for a period.", ["gst-permission-return-prepare"],
            F("tax-period-id", "id"), F("status", "text"), F("prepared-at-utc", "time"));
        yield return Entity("gst-return-line", "GST return line", "Return section aggregation.", ["gst-permission-return-prepare"],
            F("workpaper-id", "id"), F("section-code", "text"), F("taxable-value", "money"), F("tax-amount", "money"));
        yield return Entity("gst-return-submission", "GST return submission", "Filing submission reference.", ["gst-permission-return-prepare"],
            F("workpaper-id", "id"), F("status", "text"), F("acknowledgement-reference", "text", false));
        yield return Entity("gst-external-statement-import", "GST statement import", "Imported statement hash and source reference.", ["gst-permission-reconciliation-view"],
            F("gst-registration-id", "id"), F("content-hash", "text"), F("source-reference", "text"), F("period-id", "id", false));
        yield return Entity("gst-reconciliation-run", "GST reconciliation run", "Reconciliation run for a registration.", ["gst-permission-reconciliation-view"],
            F("gst-registration-id", "id"), F("status", "text"), F("correlation-id", "id"));
        yield return Entity("gst-reconciliation-item", "GST reconciliation item", "Matched or mismatched reconciliation row.", ["gst-permission-reconciliation-view"],
            F("run-id", "id"), F("match-state", "text"), F("source-reference", "text"), F("external-reference", "text", false));
        yield return Entity("gst-reconciliation-adjustment", "GST reconciliation adjustment", "Reviewed adjustment proposal. It does not change a source document or ledger.", ["gst-permission-reconciliation-view"],
            F("item-id", "id"), F("proposal", "text"), F("status", "text"), F("reason", "text"));
        yield return Entity("gst-route-distance", "GST route distance", "Distance for an origin and destination pair.", ["gst-permission-compliance-view"],
            F("origin-address-reference", "id"), F("destination-address-reference", "id"), F("distance", "distance"), F("source", "text"), F("verified-on", "date", false), F("is-active", "bool"));
    }

    private static readonly RelationSpec[] Relationships =
    [
        new("gst-registration", "legal-entity", "legal-entity-reference", "gst-legal-entity-profile"),
        new("gst-application-registration", "registration", "gst-registration-id", "gst-registration"),
        new("gst-configuration", "registration", "gst-registration-id", "gst-registration"),
        new("gst-automation-settings", "registration", "gst-registration-id", "gst-registration"),
        new("gst-registration-series", "registration", "gst-registration-id", "gst-registration"),
        new("gst-classification-attribute", "classification", "hsn-sac-id", "gst-hsn-sac-code"),
        new("gst-tax-rule-set", "notification", "notification-id", "gst-notification"),
        new("gst-tax-rule", "rule-set", "rule-set-id", "gst-tax-rule-set"),
        new("gst-tax-rate-component", "rule", "rule-id", "gst-tax-rule"),
        new("gst-tax-condition", "rule", "rule-id", "gst-tax-rule"),
        new("gst-tax-boundary", "condition", "condition-id", "gst-tax-condition"),
        new("gst-tax-document-snapshot", "compliance-document", "compliance-document-id", "gst-compliance-document"),
        new("gst-tax-line-snapshot", "document-snapshot", "document-snapshot-id", "gst-tax-document-snapshot"),
        new("gst-charge-allocation", "document-snapshot", "document-snapshot-id", "gst-tax-document-snapshot"),
        new("gst-einvoice-record", "compliance-document", "compliance-document-id", "gst-compliance-document"),
        new("gst-eway-bill-record", "compliance-document", "compliance-document-id", "gst-compliance-document"),
        new("gst-statutory-cancellation", "compliance-document", "compliance-document-id", "gst-compliance-document"),
        new("gst-compliance-batch-item", "batch", "batch-id", "gst-compliance-batch"),
        new("gst-provider-job", "batch-item", "batch-item-id", "gst-compliance-batch-item"),
        new("gst-provider-attempt", "job", "job-id", "gst-provider-job"),
        new("gst-provider-callback", "job", "job-id", "gst-provider-job"),
        new("gst-itc-eligibility-assessment", "entry", "entry-id", "gst-input-tax-credit-entry"),
        new("gst-return-workpaper", "period", "tax-period-id", "gst-tax-period"),
        new("gst-return-line", "workpaper", "workpaper-id", "gst-return-workpaper"),
        new("gst-return-submission", "workpaper", "workpaper-id", "gst-return-workpaper"),
        new("gst-reconciliation-item", "run", "run-id", "gst-reconciliation-run"),
        new("gst-reconciliation-adjustment", "item", "item-id", "gst-reconciliation-item")
    ];

    private static EntitySpec Entity(string id, string name, string description, string[] permissions, params FieldSpec[] fields) =>
        new(id, name, description, Models[id], permissions, fields);

    private static FieldSpec F(string id, string kind, bool required = true, string? defaultValue = null) => new(id, kind, required, defaultValue);

    private readonly record struct FieldSpec(string Id, string Kind, bool Required, string? Default = null);

    private sealed record EntitySpec(string Id, string Name, string Description, Type Model, string[] Permissions, FieldSpec[] Fields);

    private readonly record struct RelationSpec(string Child, string Name, string Field, string Parent);
}
