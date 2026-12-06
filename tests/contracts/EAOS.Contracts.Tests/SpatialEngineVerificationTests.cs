using NetTopologySuite;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;

namespace EAOS.Contracts.Tests;

/// <summary>
/// Verifies NetTopologySuite 2.6.0 on this runtime. It is a test dependency only.
/// EAOS.Contracts does not reference it in this increment.
/// </summary>
public class SpatialEngineVerificationTests
{
    [Fact]
    public void NetTopologySuite_checks_planar_validity_and_retains_a_z_ordinate()
    {
        var services = new NtsGeometryServices(PrecisionModel.Floating.Value, 4326);
        var factory = services.CreateGeometryFactory(4326);
        var point = factory.CreatePoint(new CoordinateZ(72.8777, 19.0760, 14));
        Assert.Equal(4326, point.SRID);
        Assert.False(point.IsEmpty);
        Assert.True(point.IsValid);
        Assert.Equal(72.8777, point.X);
        Assert.Equal(19.0760, point.Y);
        Assert.Equal(14, point.Coordinate.Z);

        Assert.True(factory.CreatePoint((Coordinate?)null).IsEmpty);

        var bowtie = new WKTReader(services).Read("POLYGON ((0 0, 1 1, 1 0, 0 1, 0 0))");
        Assert.False(bowtie.IsEmpty);
        Assert.False(bowtie.IsValid);
        Assert.Equal(0, bowtie.Coordinates[0].X);
        Assert.Equal(0, bowtie.Coordinates[0].Y);
    }
}
