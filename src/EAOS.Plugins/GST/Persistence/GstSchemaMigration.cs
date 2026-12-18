using System.Text;
using System.Text.RegularExpressions;

namespace EAOS.Plugins.GST;

/// <summary>
/// GST-owned SQL Server script. The platform schema name for plugin id <c>gst</c> is <c>p_gst</c>.
/// The host migration runner does not call this script until that registration is permitted.
/// </summary>
public static class GstSchemaMigration
{
    public const string Id = "20261214145800_GstPluginFoundation";
    public const string SchemaName = "p_gst";

    public static readonly string[] Tables =
    [
        "GstLegalEntityProfile",
        "GstRegistration",
        "GstApplicationRegistration",
        "GstConfiguration",
        "GstAutomationSettings",
        "GstRegistrationSeries",
        "GstBusinessAddressSnapshot",
        "GstHsnSacCode",
        "GstClassificationAttribute",
        "GstNotification",
        "GstTaxRuleSet",
        "GstTaxRule",
        "GstTaxRateComponent",
        "GstTaxCondition",
        "GstTaxBoundary",
        "GstTaxDeterminationResult",
        "GstTaxDocumentSnapshot",
        "GstTaxLineSnapshot",
        "GstChargeAllocation",
        "GstComplianceDocument",
        "GstEInvoiceRecord",
        "GstEWayBillRecord",
        "GstComplianceBatch",
        "GstComplianceBatchItem",
        "GstProviderJob",
        "GstProviderAttempt",
        "GstProviderCallback",
        "GstStatutoryCancellation",
        "GstComplianceAudit",
        "GstInputTaxCreditEntry",
        "GstItcEligibilityAssessment",
        "GstCapitalItcAssessment",
        "GstReverseChargeEntry",
        "GstTaxPeriod",
        "GstReturnWorkpaper",
        "GstReturnLine",
        "GstReturnSubmission",
        "GstExternalStatementImport",
        "GstReconciliationRun",
        "GstReconciliationItem",
        "GstReconciliationAdjustment",
        "GstRouteDistance"
    ];

    public static string Script(string schemaName = SchemaName)
    {
        if (!Regex.IsMatch(schemaName, "^p_[a-z][a-z0-9_]*$"))
            throw new ArgumentException("GST schema name must use the platform plugin schema pattern.", nameof(schemaName));
        var schema = "[" + schemaName + "]";
        var builder = new StringBuilder();
        builder.Append("IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'").Append(schemaName).Append("') EXEC(N'CREATE SCHEMA ").Append(schema).AppendLine("');");
        foreach (var table in Tables)
        {
            builder.Append("IF OBJECT_ID(N'").Append(schemaName).Append('.').Append(table).AppendLine("', N'U') IS NULL");
            builder.Append("CREATE TABLE ").Append(schema).Append(".[").Append(table).AppendLine("] (");
            builder.Append("    Id nvarchar(64) NOT NULL CONSTRAINT [PK_").Append(schemaName).Append('_').Append(table).AppendLine("] PRIMARY KEY,");
            builder.AppendLine("    TenantId nvarchar(64) NOT NULL,");
            builder.AppendLine("    ApplicationInstanceId nvarchar(64) NULL,");
            builder.AppendLine("    GstRegistrationId nvarchar(64) NULL,");
            if (table == "GstRegistration")
                builder.AppendLine("    Gstin nvarchar(15) NOT NULL,");
            if (table is "GstProviderJob" or "GstComplianceBatch")
                builder.AppendLine("    IdempotencyKey nvarchar(200) NOT NULL,");
            if (table == "GstTaxDocumentSnapshot")
            {
                builder.AppendLine("    SourceDocumentId nvarchar(64) NOT NULL,");
                builder.AppendLine("    SourceDocumentVersion bigint NOT NULL,");
            }

            builder.AppendLine("    Version int NOT NULL,");
            builder.AppendLine("    CreatedAtUtc datetimeoffset NOT NULL,");
            builder.AppendLine("    CreatedBy nvarchar(64) NOT NULL,");
            builder.AppendLine("    UpdatedAtUtc datetimeoffset NOT NULL,");
            builder.AppendLine("    UpdatedBy nvarchar(64) NOT NULL,");
            builder.AppendLine("    Document nvarchar(max) NOT NULL");
            builder.AppendLine(");");
            builder.Append("IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_").Append(schemaName).Append('_').Append(table).Append("_Tenant' AND object_id = OBJECT_ID(N'").Append(schemaName).Append('.').Append(table).AppendLine("'))");
            builder.Append("    CREATE INDEX [IX_").Append(schemaName).Append('_').Append(table).Append("_Tenant] ON ").Append(schema).Append(".[").Append(table).AppendLine("] (TenantId, GstRegistrationId);");
        }

        builder.Append("IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_").Append(schemaName).Append("_GstTaxDocumentSnapshot_Source' AND object_id = OBJECT_ID(N'").Append(schemaName).AppendLine(".GstTaxDocumentSnapshot'))");
        builder.Append("    CREATE UNIQUE INDEX [UX_").Append(schemaName).Append("_GstTaxDocumentSnapshot_Source] ON ").Append(schema).AppendLine(".[GstTaxDocumentSnapshot] (TenantId, GstRegistrationId, SourceDocumentId, SourceDocumentVersion);");
        builder.Append("IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_").Append(schemaName).Append("_GstProviderJob_Idempotency' AND object_id = OBJECT_ID(N'").Append(schemaName).AppendLine(".GstProviderJob'))");
        builder.Append("    CREATE UNIQUE INDEX [UX_").Append(schemaName).Append("_GstProviderJob_Idempotency] ON ").Append(schema).AppendLine(".[GstProviderJob] (TenantId, IdempotencyKey);");
        return builder.ToString();
    }
}
