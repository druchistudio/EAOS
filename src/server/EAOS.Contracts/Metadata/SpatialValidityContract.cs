namespace EAOS.Contracts.Metadata;

/// <summary>
/// Boundary for a standards-based geometry engine. <c>EAOS.Contracts</c> does not reference an engine.
/// Volumetric solid validation is not claimed by this boundary.
/// </summary>
public interface ISpatialValidityAdapter
{
    SpatialValidityResult Validate(string wellKnownText, SpatialFieldDeclaration declaration);
}

/// <summary>
/// Engine result. <see cref="VolumetricSolidsValidated"/> stays false for the approved planar adapter.
/// Coordinates are not transformed.
/// </summary>
public readonly record struct SpatialValidityResult(
    bool IsEmpty,
    bool IsPlanarValid,
    bool WithinGeographicRange,
    bool DimensionalityMatches,
    bool VolumetricSolidsValidated,
    string Limitation,
    bool Accepted);
