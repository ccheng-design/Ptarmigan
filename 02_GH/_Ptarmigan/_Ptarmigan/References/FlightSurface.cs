using System;
using System.Collections.Generic;
using Rhino.Geometry;

namespace _Ptarmigan
{
    internal sealed class FlightSurface
    {
        private readonly List<(Mesh mesh, BoundingBox box)> tiles = new();
        private readonly double scale;

        internal FlightSurface(IEnumerable<Mesh> meshes, double metersToModel)
        {
            if (!double.IsFinite(metersToModel) || metersToModel <= 0)
                throw new ArgumentException("Invalid Rhino unit conversion.");
            scale = metersToModel;
            foreach (var mesh in meshes)
            {
                if (mesh == null || mesh.Faces.Count == 0) continue;
                var box = mesh.GetBoundingBox(false);
                if (box.IsValid) tiles.Add((mesh, box));
            }
        }
        internal double? Surface(Point3d p)
        {
            double? top = null;
            foreach (var (mesh, box) in tiles)
            {
                if (p.X < box.Min.X || p.X > box.Max.X || p.Y < box.Min.Y || p.Y > box.Max.Y ||
                    (top.HasValue && top.Value >= box.Max.Z)) continue;
                var ray = new Ray3d(new Point3d(p.X, p.Y, box.Max.Z + scale), -Vector3d.ZAxis);
                double t = Rhino.Geometry.Intersect.Intersection.MeshRay(mesh, ray);
                if (t < 0 || !double.IsFinite(t)) continue;
                double z = ray.PointAt(t).Z;
                if (!top.HasValue || z > top.Value) top = z;
            }
            return top;
        }

        internal Point3d Takeoff(Point3d first, Point3d? start)
        {
            if (start.HasValue && start.Value.IsValid) return start.Value;
            if (start.HasValue) throw new ArgumentException("Invalid takeoff point.");
            var elevation = Surface(first);
            if (!elevation.HasValue)
                throw new ArgumentException("No surface under waypoint 1. Supply a takeoff point or check the mesh.");
            return new Point3d(first.X, first.Y, elevation.Value);
        }

        internal double[] ExecutionHeights(Point3d[] map, double[] clearance, Point3d start)
        {
            var result = new double[map.Length];
            for (int i = 0; i < map.Length; i++)
            {
                var z = Surface(map[i]);
                if (!z.HasValue)
                    throw new ArgumentException($"No mesh coverage at waypoint {i+1}. Check the map before exporting.");
                if (!(clearance[i] > 0))
                    throw new ArgumentException($"Height above the mesh must be positive at waypoint {i+1}.");
                result[i] = clearance[i] + (z.Value - start.Z) / scale;
            }
            return result;
        }
    }
}
