using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace _Ptarmigan
{
    // DJI Fly waylines.wpml, matching the supplied WPMZ 1.0.2 mission family.
    internal static class DjiWaylines
    {
        static readonly XNamespace K = "http://www.opengis.net/kml/2.2";
        static readonly XNamespace W = "http://www.uav.com/wpmz/1.0.2";
        const string Header = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n";
        const double CruiseSpeed = 2.5;
        internal readonly record struct Geo(double Lon, double Lat, double Alt = 0);
        internal readonly record struct Waypoint(Geo Position, double Heading);

        static XElement Tag(string name, params object[] values) => new XElement(W + name, values);

        static string Number(double value)
        {
            if (!double.IsFinite(value)) throw new ArgumentException("A numeric mission value is not finite.");
            return value.ToString("0.###############", CultureInfo.InvariantCulture);
        }

        internal static void Validate(Geo point)
        {
            if (!double.IsFinite(point.Lon) || Math.Abs(point.Lon)>180 ||
                !double.IsFinite(point.Lat) || Math.Abs(point.Lat)>90 || !double.IsFinite(point.Alt))
                throw new ArgumentException("Invalid geographic point. Check the coordinate system and Earth Anchor Point.");
        }

        // Retain the existing open Document output so previously wired definitions still work.
        internal static string Mission(string fly, string finish, string lost, string action, double speed)
        {
            if (!double.IsFinite(speed) || speed<0 || speed>15)
                throw new ArgumentException("Global transition speed must be between 0 and 15 m/s.");
            var root = new XElement(K+"kml", new XAttribute(XNamespace.Xmlns+"wpml",W.NamespaceName),
                new XElement(K+"Document", Tag("missionConfig",
                    Tag("flyToWaylineMode",fly), Tag("finishAction",finish),
                    Tag("exitOnRCLost",lost), Tag("executeRCLostAction",action),
                    Tag("globalTransitionalSpeed",Number(speed)),
                    Tag("droneInfo",Tag("droneEnumValue",68),Tag("droneSubEnumValue",0)))));
            var xml=root.ToString();
            return Header+xml.Substring(0,xml.LastIndexOf("</Document>",StringComparison.Ordinal)).TrimEnd();
        }

        static XElement ReadMission(string source)
        {
            string xml=(source??"").Trim().TrimStart('\uFEFF');
            if (xml.EndsWith("</wpml:missionConfig>",StringComparison.Ordinal))
                xml+="</Document></kml>";
            using var reader=XmlReader.Create(new StringReader(xml),new XmlReaderSettings {
                DtdProcessing=DtdProcessing.Prohibit, XmlResolver=null, MaxCharactersInDocument=2000000
            });
            var root=XElement.Load(reader);
            var config=root.Element(K+"Document")?.Element(W+"missionConfig");
            if (root.Name!=K+"kml" || config==null)
                throw new ArgumentException("Connect the MissionConfiguration output (WPMZ 1.0.2).");
            foreach (string name in new[]{"flyToWaylineMode","finishAction","exitOnRCLost","executeRCLostAction","globalTransitionalSpeed"})
            {
                var value=config.Element(W+name)?.Value.Trim();
                if (string.IsNullOrEmpty(value) || value=="XXXX")
                    throw new ArgumentException("Missing mission setting: "+name);
            }
            if (!double.TryParse(config.Element(W+"globalTransitionalSpeed").Value,NumberStyles.Float,
                    CultureInfo.InvariantCulture,out double speed) || !double.IsFinite(speed) || speed<0 || speed>15)
                throw new ArgumentException("Invalid transition speed. Recompute MissionConfiguration.");
            return config;
        }

        static XElement Gimbal(int i, bool segment, double pitch)
        {
            var param=Tag("actionActuatorFuncParam");
            if (!segment)
                param.Add(Tag("gimbalHeadingYawBase","aircraft"),Tag("gimbalRotateMode","absoluteAngle"),
                    Tag("gimbalPitchRotateEnable",1));
            param.Add(Tag("gimbalPitchRotateAngle",Number(pitch)));
            if (!segment) param.Add(Tag("gimbalRollRotateEnable",1));
            param.Add(Tag("gimbalRollRotateAngle",0));
            if (!segment)
                param.Add(Tag("gimbalYawRotateEnable",0),Tag("gimbalYawRotateAngle",0),
                    Tag("gimbalRotateTimeEnable",0),Tag("gimbalRotateTime",0));
            param.Add(Tag("payloadPositionIndex",0));
            return Tag("actionGroup",Tag("actionGroupId",segment?i+1:0),
                Tag("actionGroupStartIndex",i),Tag("actionGroupEndIndex",segment?i+1:i),
                Tag("actionGroupMode","sequence"),
                Tag("actionTrigger",Tag("actionTriggerType",segment?"betweenAdjacentPoints":"reachPoint")),
                Tag("action",Tag("actionId",0),Tag("actionActuatorFunc",segment?"gimbalEvenlyRotate":"gimbalRotate"),param));
        }

        internal static string Export(string mission,string mode,double height,double pitch,
            IReadOnlyList<Waypoint> points,Geo? poi, IReadOnlyList<double> heights = null, IReadOnlyList<double> pitches = null)
        {
            if (mode!="relativeToStartPoint" && mode!="WGS84")
                throw new ArgumentException("ExecuteHeightMode must be relativeToStartPoint or WGS84.");
            if (heights != null && heights.Count != points.Count) throw new ArgumentException("Height count must match waypoint count.");
            if (points.Count<2 || points.Count>65536) throw new ArgumentException("Invalid waypoint count.");
            if (!double.IsFinite(pitch) || pitch< -180 || pitch>180)
                throw new ArgumentException("Invalid gimbal pitch in degrees.");
            if (pitches != null && pitches.Count != points.Count)
                throw new ArgumentException("Pitch count must match waypoint count.");
            double PitchAt(int index)
            {
                double angle = pitches == null ? pitch : pitches[index];
                if (!double.IsFinite(angle) || Math.Abs(angle) > 180)
                    throw new ArgumentException($"Invalid pitch at waypoint {index + 1}.");
                return angle;
            }
            if (poi.HasValue) Validate(poi.Value);
            var target=poi.GetValueOrDefault();
            // DJI POI uses latitude first, whereas KML Point uses longitude first.
            string poiText=Number(target.Lat)+","+Number(target.Lon)+","+Number(target.Alt);
            var folder=new XElement(K+"Folder",Tag("templateId",0),Tag("executeHeightMode",mode),
                Tag("waylineId",0),Tag("autoFlightSpeed",Number(CruiseSpeed)));
            var root=new XElement(K+"kml",new XAttribute(XNamespace.Xmlns+"wpml",W.NamespaceName),
                new XElement(K+"Document",ReadMission(mission),folder));
            double distance=0;
            for (int i=0;i<points.Count;i++)
            {
                var p=points[i].Position;
                Validate(p);
                if (i>0)
                {
                    var prev=points[i-1].Position;
                    const double deg=Math.PI/180;
                    double a=Math.Pow(Math.Sin((p.Lat-prev.Lat)*deg/2),2)
                        +Math.Cos(p.Lat*deg)*Math.Cos(prev.Lat*deg)*Math.Pow(Math.Sin((p.Lon-prev.Lon)*deg/2),2);
                    double length=2*6371008.8*Math.Asin(Math.Sqrt(Math.Min(1,a)));
                    if (length<1e-5) throw new ArgumentException("Two consecutive waypoints have the same location.");
                    distance+=length;
                }
                var mark=new XElement(K+"Placemark",
                    new XElement(K+"Point",new XElement(K+"coordinates",Number(p.Lon)+","+Number(p.Lat))),
                    Tag("index",i),Tag("executeHeight",Number(heights == null ? height : heights[i])),Tag("waypointSpeed",Number(CruiseSpeed)),
                    Tag("waypointHeadingParam",Tag("waypointHeadingMode",poi.HasValue?"towardPOI":"smoothTransition"),
                        Tag("waypointHeadingAngle",Number(points[i].Heading)),Tag("waypointPoiPoint",poiText),
                        Tag("waypointHeadingAngleEnable",poi.HasValue?0:1),Tag("waypointHeadingPathMode","followBadArc"),
                        Tag("waypointHeadingPoiIndex",0)),
                    Tag("waypointTurnParam",Tag("waypointTurnMode","toPointAndStopWithContinuityCurvature"),
                        Tag("waypointTurnDampingDist",0)),Tag("useStraightLine",0));
                if (i==0) mark.Add(Gimbal(i,false,PitchAt(i)));
                if (i+1<points.Count) mark.Add(Gimbal(i,true,PitchAt(i+1)));
                mark.Add(Tag("waypointGimbalHeadingParam",Tag("waypointGimbalPitchAngle",Number(PitchAt(i))),
                    Tag("waypointGimbalYawAngle",0)));
                folder.Add(mark);
            }
            folder.Element(W+"autoFlightSpeed").AddBeforeSelf(Tag("distance",Number(distance)),
                Tag("duration",Number(distance/CruiseSpeed)));
            return Header+root;
        }
    }
}
