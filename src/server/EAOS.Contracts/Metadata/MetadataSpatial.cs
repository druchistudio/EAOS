namespace EAOS.Contracts.Metadata;

/// <summary>Approved Spatial geometry catalog. An unlisted type is rejected.</summary>
public enum SpatialGeometryType
{
    Point = 1,
    LineString = 2,
    Polygon = 3,
    MultiPoint = 4,
    MultiLineString = 5,
    MultiPolygon = 6,
    GeometryCollection = 7,
}

/// <summary>Explicit dimensionality. It is not inferred from a coordinate list.</summary>
public enum SpatialDimensionality
{
    TwoDimensional = 2,
    ThreeDimensional = 3,
}

/// <summary>Canonical EPSG:4326 axis order. X is longitude and Y is latitude.</summary>
public enum SpatialAxisOrder
{
    LongitudeLatitude = 1,
}

/// <summary>
/// The only approved validity policy. It names standards-based validation.
/// This declaration does not execute a geometry algorithm.
/// </summary>
public enum SpatialValidityPolicy
{
    StandardsBased = 1,
}

/// <summary>
/// Initial trusted CRS profile. EPSG:4326 is supported. EPSG:3857 and every other SRID are rejected.
/// </summary>
public static class InitialSpatialCrsProfile
{
    public const int Epsg4326 = 4326;

    public static bool IsSupported(int srid) => srid == Epsg4326;

    public static void RequireSupported(int srid)
    {
        if (!IsSupported(srid))
        {
            throw new ArgumentOutOfRangeException(
                nameof(srid),
                "The initial CRS profile supports EPSG:4326 only. EPSG:3857 and every other SRID are rejected.");
        }
    }
}

/// <summary>
/// Structural Spatial field declaration. SRID, geometry type, dimensionality, axis order,
/// and validity policy are required. No coordinate transformation is performed.
/// </summary>
public readonly record struct SpatialFieldDeclaration
{
    private SpatialFieldDeclaration(
        SpatialGeometryType geometryType,
        int srid,
        SpatialDimensionality dimensionality,
        SpatialAxisOrder axisOrder,
        SpatialValidityPolicy validityPolicy)
    {
        GeometryType = geometryType;
        Srid = srid;
        Dimensionality = dimensionality;
        AxisOrder = axisOrder;
        ValidityPolicy = validityPolicy;
    }

    public SpatialGeometryType GeometryType { get; }

    public int Srid { get; }

    public SpatialDimensionality Dimensionality { get; }

    public SpatialAxisOrder AxisOrder { get; }

    public SpatialValidityPolicy ValidityPolicy { get; }

    public static SpatialFieldDeclaration Create(
        SpatialGeometryType geometryType,
        int srid,
        SpatialDimensionality dimensionality,
        SpatialAxisOrder axisOrder,
        SpatialValidityPolicy validityPolicy)
    {
        if (!Enum.IsDefined(geometryType))
            throw new ArgumentOutOfRangeException(nameof(geometryType), "The geometry type is outside the approved catalog.");
        if (!Enum.IsDefined(dimensionality))
            throw new ArgumentOutOfRangeException(nameof(dimensionality), "Dimensionality must be explicit 2D or 3D.");
        if (!Enum.IsDefined(axisOrder))
            throw new ArgumentOutOfRangeException(nameof(axisOrder), "Axis order must be X = longitude and Y = latitude.");
        if (!Enum.IsDefined(validityPolicy))
            throw new ArgumentOutOfRangeException(nameof(validityPolicy), "A Spatial declaration requires the standards-based validity policy.");

        InitialSpatialCrsProfile.RequireSupported(srid);
        return new SpatialFieldDeclaration(geometryType, srid, dimensionality, axisOrder, validityPolicy);
    }
}
