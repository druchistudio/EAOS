using EAOS.Contracts.Metadata;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;

namespace EAOS.GeometryValidation;

/// <summary>
/// NetTopologySuite 2.6.0 planar validity adapter. It is not part of <c>EAOS.Contracts</c>.
/// Validity is OGC planar. A Z ordinate is retained and is not validated as a volumetric solid.
/// Coordinates are not transformed and SRID is not inferred.
/// </summary>
public sealed class NtsPlanarValidityAdapter : ISpatialValidityAdapter
{
    public const string PlanarLimitation =
        "NetTopologySuite 2.6.0 evaluates OGC planar validity and retains Z as an ordinate. It does not validate volumetric solids.";

    public SpatialValidityResult Validate(string wellKnownText, SpatialFieldDeclaration declaration)
    {
        ArgumentNullException.ThrowIfNull(wellKnownText);
        if (!InitialSpatialCrsProfile.IsSupported(declaration.Srid) || declaration.AxisOrder != SpatialAxisOrder.LongitudeLatitude)
        {
            return Reject("The initial CRS profile supports EPSG:4326 only. No coordinate transformation is performed.");
        }

        var services = new NtsGeometryServices(PrecisionModel.Floating.Value, InitialSpatialCrsProfile.Epsg4326);
        Geometry geometry;
        try
        {
            geometry = new WKTReader(services).Read(wellKnownText);
        }
        catch (Exception exception) when (exception is ParseException or ArgumentException)
        {
            return Reject("The geometry text is not a supported geometry.");
        }

        if (geometry is null)
            return Reject("The geometry text did not produce a geometry.");

        var originalX = geometry.Coordinates.Length == 0 ? 0 : geometry.Coordinates[0].X;
        var originalY = geometry.Coordinates.Length == 0 ? 0 : geometry.Coordinates[0].Y;
        geometry.SRID = declaration.Srid;
        if (geometry.Coordinates.Length > 0 && (geometry.Coordinates[0].X != originalX || geometry.Coordinates[0].Y != originalY))
            return Reject("Coordinate transformation is not performed.");

        var empty = geometry.IsEmpty;
        var planarValid = !empty && geometry.IsValid;
        var dimensionalityMatches = DimensionalityMatches(geometry, declaration.Dimensionality);
        var withinRange = CoordinatesWithinRange(geometry);
        var catalogMatches = CatalogMatches(geometry, declaration.GeometryType);
        var accepted = !empty && planarValid && dimensionalityMatches && withinRange && catalogMatches;
        return new SpatialValidityResult(
            empty,
            planarValid,
            withinRange,
            dimensionalityMatches && catalogMatches,
            VolumetricSolidsValidated: false,
            PlanarLimitation,
            accepted);
    }

    private static SpatialValidityResult Reject(string limitation) =>
        new(false, false, false, false, false, limitation, false);

    private static bool DimensionalityMatches(Geometry geometry, SpatialDimensionality dimensionality)
    {
        var hasZ = geometry.Coordinates.Any(coordinate => !double.IsNaN(coordinate.Z));
        return dimensionality == SpatialDimensionality.ThreeDimensional ? hasZ : !hasZ;
    }

    private static bool CoordinatesWithinRange(Geometry geometry)
    {
        foreach (var coordinate in geometry.Coordinates)
        {
            if (coordinate.X < -180 || coordinate.X > 180 || coordinate.Y < -90 || coordinate.Y > 90)
                return false;
        }

        return true;
    }

    private static bool CatalogMatches(Geometry geometry, SpatialGeometryType declared)
    {
        if (geometry is GeometryCollection collection && geometry is not MultiPoint && geometry is not MultiLineString && geometry is not MultiPolygon)
        {
            if (declared != SpatialGeometryType.GeometryCollection)
                return false;
            return collection.Geometries.All(member => member is not GeometryCollection && CatalogMatches(member, Map(member)));
        }

        return Map(geometry) == declared;
    }

    private static SpatialGeometryType Map(Geometry geometry) => geometry switch
    {
        Point => SpatialGeometryType.Point,
        LineString => SpatialGeometryType.LineString,
        Polygon => SpatialGeometryType.Polygon,
        MultiPoint => SpatialGeometryType.MultiPoint,
        MultiLineString => SpatialGeometryType.MultiLineString,
        MultiPolygon => SpatialGeometryType.MultiPolygon,
        GeometryCollection => SpatialGeometryType.GeometryCollection,
        _ => (SpatialGeometryType)0,
    };
}
