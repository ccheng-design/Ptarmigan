using Grasshopper.Kernel;
using static _Ptarmigan.DjiWaylines;
using Rhino.Geometry;


using System;


namespace _Ptarmigan
{
    public class FlightPath : _Ptarmigan.DroneComponent
    {
        /// <summary>
        /// Initializes a new instance of the MyComponent1 class.
        /// </summary>
        public FlightPath()
          : base("FlightPath", "FlightP",
              "Exports an ordered point list or 11 curve samples as waylines.wpml (WPMZ 1.0.2)",
              "Ptarmigan", "Drone")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("MissionConfig", "MC", "Mission Configuration text; Use the Mission Configuration Component!", GH_ParamAccess.item);
            pManager.AddTextParameter("ExecuteHeightMode", "EHM", "relativeToStartPoint or WGS84", GH_ParamAccess.item, "relativeToStartPoint");
            pManager.AddCurveParameter("FlightPath","FP","Rhino map curve by default. Disable EA for WGS84 X longitude, Y latitude in degrees.",GH_ParamAccess.item);
            pManager.AddNumberParameter("Height", "H", "One height or one per waypoint in meters. With AGL on, height is above the supplied mesh.", GH_ParamAccess.list, 40.0);
            pManager.AddNumberParameter("Gimbal Pitch", "Pitch", "Manual degrees from horizontal. One angle or one per waypoint. Negative looks down.", GH_ParamAccess.list, -20.0);
            pManager.AddPointParameter("PointofInterest", "POI", "Optional target in same coordinates as curve. Geographic Z in meters.", GH_ParamAccess.item);
            pManager[2].Optional = true;
            pManager[5].Optional = true;
            pManager.AddBooleanParameter("UseEarthAnchor", "EA",
                "Convert Rhino model coordinates to geographic coordinates using the document Earth Anchor Point (local approximation).",
                GH_ParamAccess.item, true);
            pManager.AddTextParameter("Map Source", "MapSrc",
                "Google Tiles or OSM. Use the same Earth Anchor Point and Heron SRS as the imported map.",
                GH_ParamAccess.item, "Google Tiles");
            pManager.AddPointParameter("Flight Points", "Flight Points", "Ordered points in the same coordinates as FP. Overrides the curve without resampling.", GH_ParamAccess.list);
            pManager[8].Optional = true;
            pManager.AddBooleanParameter("Relative to Terrain", "AGL",
                "False uses ExecuteHeightMode directly. True converts mesh clearances to heights relative to takeoff at each waypoint. Requires relativeToStartPoint.",
                GH_ParamAccess.item, false);
            pManager.AddMeshParameter("Surface Meshes", "M",
                "Topo for ground elevation, or Google Tiles for the highest visible surface including buildings and trees. Use Rhino map coordinates.",
                GH_ParamAccess.list);
            pManager.AddPointParameter("Takeoff Point", "Start",
                "Actual takeoff location in Rhino model coordinates, including elevation. Defaults to the highest mesh hit at waypoint 1.",
                GH_ParamAccess.item);
            pManager[10].Optional = true;
            pManager[10].DataMapping = GH_DataMapping.Flatten;
            pManager[11].Optional = true;
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddTextParameter(".wpml Flight Path", ".wpml", ".wpml file", GH_ParamAccess.item);
            pManager.AddVectorParameter("Flight Tangent Vectors", "V", "Flight Tangent Vectors", GH_ParamAccess.list);
            pManager.AddPointParameter("Flight Points", "P", "Original input waypoints or curve samples", GH_ParamAccess.list);
            pManager.AddPointParameter("Map Points", "Map", "Rhino map positions at curve elevation (requires Earth Anchor Point)", GH_ParamAccess.list);
            pManager.AddPointParameter("DJI Points", "DJI", "X longitude, Y latitude, Z execution height in meters in the selected height mode", GH_ParamAccess.list);
            pManager.AddNumberParameter("Height", "H", "Converted DJI execution heights in meters. Connect to Preview Flight Path H.", GH_ParamAccess.list);
            pManager.AddPointParameter("Takeoff Point", "Start", "Takeoff reference used for relative heights, when available. Connect to Preview Flight Path Start.", GH_ParamAccess.item);
            pManager.AddPointParameter("Map Point of Interest", "POI", "Camera target in Rhino map coordinates for Preview Flight Path.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Gimbal Pitch", "Pitch", "Exported pitch in degrees at each waypoint. Connect to Preview Flight Path Pitch.", GH_ParamAccess.list);
        }

        protected override void SolveDrone(IGH_DataAccess DA)
        {
            string mission = null, mode = null;

            var pitchValues = new System.Collections.Generic.List<double>();
            var values = new System.Collections.Generic.List<double>();
            bool local = true;
            Point3d target = Point3d.Unset;
            if (!DA.GetData(0, ref mission) || !DA.GetData(1, ref mode) ||
                !DA.GetDataList(3, values) ||
                !DA.GetDataList(4, pitchValues) || !DA.GetData(6, ref local)) return;
            string source = "Google Tiles";
            if (Params.Input.Count > 7 && !DA.GetData(7, ref source)) return;
            bool hasTarget = DA.GetData(5, ref target);
            bool agl = false;
            if (Params.Input.Count > 9 && !DA.GetData(9, ref agl)) return;
            var meshes = new System.Collections.Generic.List<Mesh>();
            if (Params.Input.Count > 10) DA.GetDataList(10, meshes);
            var start = Point3d.Unset;
            bool hasStart = Params.Input.Count > 11 && DA.GetData(11, ref start);
            Message = agl ? "Above mesh" : mode == "WGS84" ? "WGS84" : "Relative to takeoff";
            if (agl && (mode != "relativeToStartPoint" || meshes.Count == 0))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "AGL requires relativeToStartPoint and a surface mesh.");
                return;
            }

            try
            {
                if (!FlightRoute.Read(this, DA, 2, 8, out var points, out var tangents)) return;
                var heights = FlightRoute.Heights(values, points, 40);
                var transform = Transform.Identity;
                bool latitudeFirst = false;
                var doc = Rhino.RhinoDoc.ActiveDoc;
                var anchor = doc?.EarthAnchorPoint;
                bool mapped = anchor != null && anchor.EarthLocationIsSet();
                source = source.Trim();
                bool useOsm = source.Equals("OSM", StringComparison.OrdinalIgnoreCase);
                if (!useOsm && !source.Equals("Google Tiles", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Set MapSrc to OSM or Google Tiles.");
                Message = useOsm ? "OSM" : "Google Tiles";
                if (local && !mapped)
                {
                    AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Set the same Earth Anchor Point used to import the map.");
                    return;
                }
                using var osm = useOsm && mapped ? new OsmFlightMap() : null;
                if (mapped && !useOsm)
                {
                    transform = Heron.Convert.XYZToWGSTransform();
                    var north = transform * anchor.ModelNorth;
                    if (!transform.IsValid || !north.IsValid || north.IsZero)
                        throw new ArgumentException("Invalid Earth Anchor Point orientation.");
                    latitudeFirst = Math.Abs(north.X) > Math.Abs(north.Y);
                }

                var mapPoints = mapped ? new Point3d[points.Length] : Array.Empty<Point3d>();
                if (!mapped)
                    AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, "Set an Earth Anchor Point for the map preview.");
                if (!transform.TryGetInverse(out Transform toMap))
                    throw new ArgumentException("Cannot invert Earth Anchor Point transform.");
                double metersToModel = mapped ? Rhino.RhinoMath.UnitScale(Rhino.UnitSystem.Meters, doc.ModelUnitSystem) : 1;

                Geo ConvertPoint(Point3d point)
                {
                    if (!point.IsValid) throw new ArgumentException("Invalid curve or target point.");
                    if (!local) return new Geo(point.X, point.Y, point.Z);
                    var p = osm != null ? osm.ToWgs(point) : transform * point;
                    return latitudeFirst ? new Geo(p.Y, p.X, p.Z) : new Geo(p.X, p.Y, p.Z);
                }

                Point3d Preview(Geo p)
                {
                    var xyz = new Point3d(p.Lon, p.Lat, p.Alt);
                    return osm != null ? osm.ToMap(xyz) :
                        toMap * (latitudeFirst ? new Point3d(p.Lat, p.Lon, p.Alt) : xyz);
                }

                if (!local) transform = Transform.Identity;

                var route = new Waypoint[points.Length];
                for (int i = 0; i < points.Length; i++)
                {
                    var position = ConvertPoint(points[i]);
                    Validate(position);
                    if (mapped)
                    {
                        mapPoints[i] = Preview(position);
                        if (!mapPoints[i].IsValid || (local && mapPoints[i].DistanceTo(points[i]) > 0.01 * metersToModel))
                            throw new ArgumentException("Map conversion failed the 1 cm round-trip check at waypoint " + i + ".");
                    }

                    var direction = transform * tangents[i];
                    if (local && osm != null && !hasTarget)
                    {
                        // Project a one-meter tangent to account for projected grid north.

                        var ahead = ConvertPoint(points[i] + metersToModel * tangents[i]);
                        direction = new Vector3d(Math.IEEERemainder(ahead.Lon - position.Lon, 360),
                            ahead.Lat - position.Lat, 0);
                    }
                    double east = (local && latitudeFirst ? direction.Y : direction.X) * Math.Cos(position.Lat * Math.PI / 180);
                    double northward = local && latitudeFirst ? direction.X : direction.Y;
                    if (!hasTarget && east == 0 && northward == 0)
                        throw new ArgumentException("Cannot determine heading from a vertical tangent.");
                    route[i] = new Waypoint(position, hasTarget ? 0 : Math.Atan2(east, northward) * 180 / Math.PI);
                }

                Point3d? takeoff = null;
                if (mode == "relativeToStartPoint")
                {
                    if (hasStart) takeoff = start;
                    if (agl)
                    {
                        if (!mapped)
                        {
                            AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Set the Earth Anchor Point to align terrain and waypoints.");
                            return;
                        }
                        var terrain = new FlightSurface(meshes, metersToModel);
                        // Use the original model XY to avoid projection rounding at mesh edges.
                        var samples = local ? points : mapPoints;
                        takeoff = terrain.Takeoff(samples[0], takeoff);
                        if (!hasStart)
                            AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, "Assuming takeoff on the mesh at waypoint 1. Connect Start for a different launch elevation.");
                        heights = terrain.ExecutionHeights(samples, heights, takeoff.Value);
                    }
                }

                Geo? poi = hasTarget ? ConvertPoint(target) : null;
                var mapTarget = hasTarget && mapped ? (local ? target : Preview(poi.Value)) : Point3d.Unset;
                var pitches = FlightPitch.Manual(pitchValues, points.Length);
                string xml = Export(mission, mode, heights[0], pitches[0], route, poi, heights, pitches);
                DA.SetData(0, xml);
                DA.SetDataList(1, tangents);
                DA.SetDataList(2, points);
                DA.SetDataList(3, local ? points : mapPoints);
                var dji = new Point3d[route.Length];
                for (int i = 0; i < route.Length; i++)
                    dji[i] = new Point3d(route[i].Position.Lon, route[i].Position.Lat, heights[i]);
                DA.SetDataList(4, dji);
                DA.SetDataList(5, heights);
                if (takeoff.HasValue) DA.SetData(6, takeoff.Value);
                if (hasTarget && mapped) DA.SetData(7, mapTarget);
                DA.SetDataList(8, pitches);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is System.Xml.XmlException)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, ex.Message);
            }
        }

        protected override System.Drawing.Bitmap Icon => null;
        public override Guid ComponentGuid => new Guid("BBEEECE9-BB92-4562-B219-997771495C02");
    }
}
