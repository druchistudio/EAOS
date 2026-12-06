using EAOS.Contracts.Metadata;

namespace EAOS.Contracts.Tests;

public class MetadataSpatialTests
{
    [Theory]
    [InlineData(SpatialGeometryType.Point)]
    [InlineData(SpatialGeometryType.LineString)]
    [InlineData(SpatialGeometryType.Polygon)]
    [InlineData(SpatialGeometryType.MultiPoint)]
    [InlineData(SpatialGeometryType.MultiLineString)]
    [InlineData(SpatialGeometryType.MultiPolygon)]
    [InlineData(SpatialGeometryType.GeometryCollection)]
    public void Accepts_every_approved_geometry_type_on_epsg_4326(SpatialGeometryType geometryType)
    {
        var twoDimensional = SpatialFieldDeclaration.Create(
            geometryType,
            InitialSpatialCrsProfile.Epsg4326,
            SpatialDimensionality.TwoDimensional,
            SpatialAxisOrder.LongitudeLatitude,
            SpatialValidityPolicy.StandardsBased);
        var threeDimensional = SpatialFieldDeclaration.Create(
            geometryType,
            4326,
            SpatialDimensionality.ThreeDimensional,
            SpatialAxisOrder.LongitudeLatitude,
            SpatialValidityPolicy.StandardsBased);

        Assert.Equal(geometryType, twoDimensional.GeometryType);
        Assert.Equal(4326, twoDimensional.Srid);
        Assert.Equal(SpatialDimensionality.TwoDimensional, twoDimensional.Dimensionality);
        Assert.Equal(SpatialAxisOrder.LongitudeLatitude, twoDimensional.AxisOrder);
        Assert.Equal(SpatialValidityPolicy.StandardsBased, twoDimensional.ValidityPolicy);
        Assert.Equal(SpatialDimensionality.ThreeDimensional, threeDimensional.Dimensionality);
    }

    [Theory]
    [InlineData(3857)]
    [InlineData(0)]
    [InlineData(4269)]
    public void Rejects_epsg_3857_and_other_unsupported_srids(int srid)
    {
        Assert.False(InitialSpatialCrsProfile.IsSupported(srid));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpatialFieldDeclaration.Create(
            SpatialGeometryType.Point,
            srid,
            SpatialDimensionality.TwoDimensional,
            SpatialAxisOrder.LongitudeLatitude,
            SpatialValidityPolicy.StandardsBased));
    }

    [Fact]
    public void Rejects_omitted_or_unknown_spatial_members()
    {
        Assert.True(InitialSpatialCrsProfile.IsSupported(4326));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpatialFieldDeclaration.Create(
            (SpatialGeometryType)0,
            4326,
            SpatialDimensionality.TwoDimensional,
            SpatialAxisOrder.LongitudeLatitude,
            SpatialValidityPolicy.StandardsBased));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpatialFieldDeclaration.Create(
            SpatialGeometryType.Point,
            4326,
            (SpatialDimensionality)0,
            SpatialAxisOrder.LongitudeLatitude,
            SpatialValidityPolicy.StandardsBased));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpatialFieldDeclaration.Create(
            SpatialGeometryType.Point,
            4326,
            SpatialDimensionality.TwoDimensional,
            (SpatialAxisOrder)0,
            SpatialValidityPolicy.StandardsBased));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpatialFieldDeclaration.Create(
            SpatialGeometryType.Point,
            4326,
            SpatialDimensionality.TwoDimensional,
            SpatialAxisOrder.LongitudeLatitude,
            (SpatialValidityPolicy)0));
    }
}
