using EAOS.Contracts.Metadata;
using EAOS.GeometryValidation;

namespace EAOS.Contracts.Tests;

public class SpatialValidityAdapterTests
{
    private readonly NtsPlanarValidityAdapter _adapter = new();

    [Fact]
    public void Accepts_a_3d_point_and_rejects_empty_invalid_and_out_of_range_geometry()
    {
        var point = Declaration(SpatialGeometryType.Point, SpatialDimensionality.ThreeDimensional);
        var valid = _adapter.Validate("POINT Z (72.8777 19.0760 14)", point);
        Assert.True(valid.Accepted);
        Assert.False(valid.IsEmpty);
        Assert.True(valid.IsPlanarValid);
        Assert.False(valid.VolumetricSolidsValidated);
        Assert.Contains("planar", valid.Limitation, StringComparison.OrdinalIgnoreCase);

        var empty = _adapter.Validate("POINT EMPTY", Declaration(SpatialGeometryType.Point, SpatialDimensionality.TwoDimensional));
        Assert.True(empty.IsEmpty);
        Assert.False(empty.Accepted);

        var bowtie = _adapter.Validate("POLYGON ((0 0, 1 1, 1 0, 0 1, 0 0))", Declaration(SpatialGeometryType.Polygon, SpatialDimensionality.TwoDimensional));
        Assert.False(bowtie.IsEmpty);
        Assert.False(bowtie.IsPlanarValid);
        Assert.False(bowtie.Accepted);

        var outside = _adapter.Validate("POINT (181 0)", Declaration(SpatialGeometryType.Point, SpatialDimensionality.TwoDimensional));
        Assert.False(outside.WithinGeographicRange);
        Assert.False(outside.Accepted);
    }

    [Fact]
    public void Rejects_epsg_3857_without_transforming_coordinates()
    {
        var unsupported = SpatialFieldDeclaration.Create(
            SpatialGeometryType.Point,
            InitialSpatialCrsProfile.Epsg4326,
            SpatialDimensionality.TwoDimensional,
            SpatialAxisOrder.LongitudeLatitude,
            SpatialValidityPolicy.StandardsBased);
        Assert.Throws<ArgumentOutOfRangeException>(() => SpatialFieldDeclaration.Create(
            SpatialGeometryType.Point,
            3857,
            SpatialDimensionality.TwoDimensional,
            SpatialAxisOrder.LongitudeLatitude,
            SpatialValidityPolicy.StandardsBased));

        var collection = _adapter.Validate(
            "GEOMETRYCOLLECTION (POINT (1 2), POINT (3 4))",
            Declaration(SpatialGeometryType.GeometryCollection, SpatialDimensionality.TwoDimensional));
        Assert.True(collection.Accepted);
        Assert.Equal(InitialSpatialCrsProfile.Epsg4326, unsupported.Srid);
    }

    private static SpatialFieldDeclaration Declaration(SpatialGeometryType type, SpatialDimensionality dimensionality) =>
        SpatialFieldDeclaration.Create(type, InitialSpatialCrsProfile.Epsg4326, dimensionality, SpatialAxisOrder.LongitudeLatitude, SpatialValidityPolicy.StandardsBased);
}
