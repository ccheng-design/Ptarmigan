using Grasshopper.Kernel;
using Rhino.Geometry;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace _Ptarmigan
{
    public class PreviewFlightPath : DroneComponent
    {
        public PreviewFlightPath() : base("Preview Flight Path", "PreviewFP",
            "Show waypoint order, heights and travel direction in the Rhino viewport. Connect FlightPath Map and H. Mesh alignment uses heights relative to takeoff.",
            "Ptarmigan", "Drone") { }

        private readonly List<Line> legs = new();
        private readonly Dictionary<Point3d, string> labels = new();
        private readonly List<Line> drops = new();
        private readonly List<(Point3d point, Vector3d heading, Vector3d camera)> markers = new();
        private readonly HashSet<Point3d> targets = new();
        private BoundingBox bounds = BoundingBox.Empty;
        public override bool IsPreviewCapable => true;
        public override BoundingBox ClippingBox => bounds;
        public override Guid ComponentGuid => new Guid("96ED3189-823F-4B6C-AE37-65280D35B456");
        protected override Bitmap Icon => null;

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddCurveParameter("Flight Curve", "FP", "Optional Rhino curve sampled like FlightPath.", GH_ParamAccess.item);
            p.AddPointParameter("Flight Points", "Flight Points", "Ordered Rhino points. Use FlightPath Map. Takes precedence over FP.", GH_ParamAccess.list);
            p.AddNumberParameter("Height", "H", "One height or one per point in meters. Connect FlightPath H. Defaults to 40 m with tiles, otherwise model Z.", GH_ParamAccess.list);
            p.AddMeshParameter("Surface Meshes", "M", "Use the same topo or Google Tiles meshes as FlightPath. Uses the highest surface at the start XY as the takeoff reference for relative heights.", GH_ParamAccess.list);
            p.AddPointParameter("Takeoff Point", "Start", "Optional actual takeoff point in Rhino. Connect FlightPath Start to use its takeoff elevation.", GH_ParamAccess.item);
            p.AddPointParameter("Point of Interest", "POI", "Rhino map target for camera heading. Connect FlightPath POI. Pitch is controlled separately.", GH_ParamAccess.item);
            p.AddNumberParameter("Gimbal Pitch", "Pitch", "Camera pitch in degrees from horizontal. One or one per waypoint. Connect FlightPath Pitch. Default -20.", GH_ParamAccess.list);
            p.AddVectorParameter("Flight Tangents", "V", "Optional Rhino model tangents from FlightPath V for curve headings. POI takes precedence.", GH_ParamAccess.list);
            for (int i = 0; i < 8; i++) p[i].Optional = true;
            p[3].DataMapping = GH_DataMapping.Flatten;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddTextParameter("Labels", "L", "Number and height in flight order.", GH_ParamAccess.list);
            p.AddNumberParameter("Heights", "H", "Displayed heights in meters.", GH_ParamAccess.list);
            p.AddPointParameter("Elevated Flight Points", "P", "Final preview positions in Rhino model units, after mesh and takeoff alignment, in flight order.", GH_ParamAccess.list);
            p.AddVectorParameter("Camera Directions", "Cam", "Unit camera vectors including gimbal pitch, in flight order.", GH_ParamAccess.list);
        }

        public override void ClearData()
        {
            base.ClearData();
            markers.Clear();
            targets.Clear();
            legs.Clear();
            drops.Clear();
            Message = string.Empty;
            labels.Clear();
            bounds = BoundingBox.Empty;
        }

        protected override void SolveDrone(IGH_DataAccess data)
        {
            if (!FlightRoute.Read(this, data, 0, 1, out var points, out var directions)) return;
            var values = new List<double>();
            data.GetDataList(2, values);
            var meshes = new List<Mesh>();
            if (Params.Input.Count > 3) data.GetDataList(3, meshes);
            Point3d start = Point3d.Unset;
            bool hasStart = Params.Input.Count > 4 && data.GetData(4, ref start);
            bool relative = meshes.Count > 0 || hasStart;
            var heights = FlightRoute.Heights(values, points, relative ? 40d : null);
            if (relative && !Align(points, heights, meshes, hasStart ? start : null)) return;
            var target = Point3d.Unset;
            bool hasTarget = Params.Input.Count > 5 && data.GetData(5, ref target) && target.IsValid;
            var pitchValues = new List<double>();
            if (Params.Input.Count > 6) data.GetDataList(6, pitchValues);
            var pitches = FlightPitch.Manual(pitchValues, points.Length);
            var supplied = new List<Vector3d>();
            if (!hasTarget && Params.Input.Count > 7 && data.GetDataList(7, supplied) && supplied.Count > 0)
            {
                if (supplied.Count != points.Length)
                {
                    AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Supply one flight tangent per waypoint.");
                    return;
                }
                directions = supplied.ToArray();
            }
            if (hasTarget)
            {
                targets.Add(target);
                bounds.Union(target);
            }
            var cameras = new Vector3d[points.Length];

            var text = new string[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var point = points[i];
                var heading = hasTarget ? target - point : directions[i];
                heading.Z = 0;
                if (!heading.Unitize())
                {
                    heading = directions[i];
                    heading.Z = 0;
                    if (!heading.Unitize()) heading = Vector3d.YAxis;
                    AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"No horizontal bearing at waypoint {i+1}. Using route heading or model north.");
                }
                double radians = pitches[i] * Math.PI / 180;
                cameras[i] = heading * Math.Cos(radians) + Vector3d.ZAxis * Math.Sin(radians);
                markers.Add((point, heading, cameras[i]));
                bounds.Union(point);
                if (i > 0) legs.Add(new Line(points[i - 1], point));
                text[i] = (i + 1) + "  |  " + heights[i].ToString("0.###", CultureInfo.InvariantCulture) + " m";
                // Combine repeated stops, including the start and finish of a closed path.
                labels[point] = labels.TryGetValue(point, out var previous) ? previous + "  /  " + text[i] : text[i];
            }
            Message = relative ? "Relative to takeoff (m)" : values.Count == 0 ? "Model Z (m)" : "Supplied heights (m)";
            data.SetDataList(0, text);
            data.SetDataList(1, heights);
            data.SetDataList(2, points);
            data.SetDataList(3, cameras);
        }

        private bool Align(Point3d[] points, double[] heights, List<Mesh> meshes, Point3d? start)
        {
            var doc = Rhino.RhinoDoc.ActiveDoc;
            if (doc == null || (start.HasValue && !start.Value.IsValid))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "A Rhino document and valid takeoff coordinates are required.");
                return false;
            }
            double scale = Rhino.RhinoMath.UnitScale(Rhino.UnitSystem.Meters, doc.ModelUnitSystem);
            var terrain = new FlightSurface(meshes, scale);
            var origin = terrain.Takeoff(points[0], start);
            int missing = 0, below = 0;
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i];
                var surface = terrain.Surface(p);
                points[i] = new Point3d(p.X, p.Y, origin.Z + heights[i] * scale);
                if (!surface.HasValue) { missing++; continue; }
                if (points[i].Z <= surface.Value) below++;
                var foot = new Point3d(p.X, p.Y, surface.Value);
                if (foot != points[i]) drops.Add(new Line(foot, points[i]));
                bounds.Union(foot);
            }
            if (missing > 0 && meshes.Count > 0)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"No mesh coverage at {missing} waypoint(s).");
            if (below > 0)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"{below} waypoint(s) at or below the visible mesh surface.");
            return true;
        }

        public override void DrawViewportWires(IGH_PreviewArgs args)
        {
            var ink = Color.FromArgb(19, 36, 54);
            var accent = Attributes?.Selected == true ? Color.Gold : Color.FromArgb(39, 222, 233);
            foreach (var drop in drops)
                args.Display.DrawLine(drop, drop.To.Z <= drop.From.Z ? Color.OrangeRed : Color.SlateGray, 1);
            foreach (var leg in legs)
            {
                args.Display.DrawLine(leg, ink, 5);
                args.Display.DrawLine(leg, accent, 3);
                args.Display.DrawArrowHead(leg.PointAt(0.55), leg.UnitTangent, accent, 15, 0);
            }
            var gold = Color.FromArgb(255, 182, 47);
            var view = args.Viewport;
            foreach (var marker in markers)
            {
                var p = marker.point;
                if (!view.GetWorldToScreenScale(p, out double scale) || !(scale > 0)) continue;
                // Billboard the triangle so it stays legible when the model is tilted.
                var forward = marker.heading - view.CameraZ * (marker.heading * view.CameraZ);
                if (!forward.Unitize())
                {
                    args.Display.DrawDot(p, marker.heading * view.CameraZ > 0 ? "⊙" : "⊗", ink, gold);
                    continue;
                }
                var side = Vector3d.CrossProduct(view.CameraZ, forward);
                var tip = p + forward * (16 / scale);
                var back = p - forward * (8 / scale);
                var left = back - side * (9 / scale);
                var right = back + side * (9 / scale);
                var aim = p + marker.camera * (39 / scale);
                args.Display.DrawLine(p, aim, ink, 4);
                args.Display.DrawLine(p, aim, gold, 2);
                args.Display.DrawPolygon(new[] { tip, left, right }, gold, true);
                args.Display.DrawPolygon(new[] { tip, left, back }, Color.FromArgb(255, 222, 116), true);
                args.Display.DrawPolyline(new[] { tip, left, right, tip }, ink, 2);
            }
            foreach (var label in labels)
                if (view.GetWorldToScreenScale(label.Key, out double s) && s > 0)
                    args.Display.DrawDot(label.Key + view.CameraY * (31 / s), label.Value, ink, Color.White);
            foreach (var target in targets)
                args.Display.DrawDot(target, "POI", gold, ink);
        }
    }
}
