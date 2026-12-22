using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace _Ptarmigan
{
    internal static class FlightRoute
    {
        internal static bool Read(GH_Component component, IGH_DataAccess data, int curveIndex, int pointIndex,
            out Point3d[] points, out Vector3d[] directions)
        {
            points = null;
            directions = null;
            Curve curve = null;
            var list = new List<Point3d>();
            bool hasCurve = data.GetData(curveIndex, ref curve);
            if (component.Params.Input.Count > pointIndex) data.GetDataList(pointIndex, list);
            if (list.Count > 0)
            {
                if (hasCurve) component.AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, "Using the ordered points. The curve is ignored.");
                if (list.Count < 2 || list.Exists(p => !p.IsValid))
                {
                    component.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Provide at least two valid points in flight order.");
                    return false;
                }
                points = list.ToArray();
                directions = new Vector3d[points.Length];
                for (int i = 0; i < points.Length - 1; i++)
                {
                    directions[i] = points[i + 1] - points[i];
                    if (!directions[i].Unitize())
                    {
                        component.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"Waypoints {i+1} and {i+2} coincide.");
                        return false;
                    }
                }
                directions[^1] = directions[^2];
                return true;
            }
            if (!hasCurve || curve == null || !curve.IsValid || curve.GetLength() <= 0)
            {
                component.AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Connect a flight curve or an ordered list of points.");
                return false;
            }
            var parameters = curve.DivideByCount(10, true, out points);
            if (parameters?.Length != 11 || points?.Length != 11)
            {
                component.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Could not sample 11 waypoints from the curve.");
                return false;
            }
            directions = Array.ConvertAll(parameters, curve.TangentAt);
            return true;
        }

        internal static double[] Heights(List<double> values, Point3d[] points, double? fallback)
        {
            if (values.Count > 1 && values.Count != points.Length)
                throw new ArgumentException("Supply one height or one height per waypoint in meters.");
            var heights = new double[points.Length];
            double scale = fallback.HasValue || values.Count > 0 ? 1 :
                Rhino.RhinoMath.UnitScale(Rhino.RhinoDoc.ActiveDoc.ModelUnitSystem, Rhino.UnitSystem.Meters);
            for (int i = 0; i < points.Length; i++)
            {
                heights[i] = values.Count == 0 ? fallback ?? points[i].Z * scale : values[values.Count == 1 ? 0 : i];
                if (!Rhino.RhinoMath.IsValidDouble(heights[i]))
                    throw new ArgumentException($"Invalid height at waypoint {i+1}.");
            }
            return heights;
        }
    }
}
