using System;
using OSGeo.OSR;
using Rhino.Geometry;

namespace _Ptarmigan
{
    // Mirror ImportOSM's WGS84 -> Heron SRS -> model pipeline in both directions.
    internal sealed class OsmFlightMap : IDisposable
    {
        private SpatialReference map, wgs;
        private CoordinateTransformation forward, reverse;
        private readonly Transform toModel, fromModel;

        public OsmFlightMap()
        {
            try
            {
                _Ptarmigan.MapRuntime.EnsureLoaded();
                map = new SpatialReference("");
                wgs = new SpatialReference("");
                if (map.SetFromUserInput(Heron.HeronSRS.Instance.SRS) != 0 ||
                    wgs.SetFromUserInput("WGS84") != 0)
                    throw new InvalidOperationException("Invalid Heron map coordinate system.");
                map.SetAxisMappingStrategy(AxisMappingStrategy.OAMS_TRADITIONAL_GIS_ORDER);
                wgs.SetAxisMappingStrategy(AxisMappingStrategy.OAMS_TRADITIONAL_GIS_ORDER);
                toModel = Heron.Convert.GetUserSRSToHeronSRSTransform(map);
                if (!toModel.IsValid || !toModel.TryGetInverse(out fromModel))
                    throw new InvalidOperationException("Cannot invert the OSM map transform.");
                forward = new CoordinateTransformation(wgs, map);
                reverse = new CoordinateTransformation(map, wgs);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public Point3d ToMap(Point3d p) =>
            toModel * Heron.Convert.OSRTransformPoint3dToPoint3d(p, forward);

        public Point3d ToWgs(Point3d p) =>
            Heron.Convert.OSRTransformPoint3dToPoint3d(fromModel * p, reverse);

        public void Dispose()
        {
            reverse?.Dispose();
            forward?.Dispose();
            map?.Dispose();
            wgs?.Dispose();
        }
    }
}
