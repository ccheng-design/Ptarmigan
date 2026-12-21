using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using OSGeo.GDAL;
using OSGeo.OGR;
using OSGeo.OSR;

namespace _Ptarmigan
{
    internal static class MapRuntime
    {
        private static readonly Lazy<bool> Ready = new Lazy<bool>(Initialize);
        internal static void EnsureLoaded() => _ = Ready.Value;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibraryEx(string path, IntPtr file, uint flags);

        // Heron 0.5.0 builds a relative gdal/share path when its exact GHA version
        // is absent. PROJ needs the package root as well as the proj.db directory.
        internal static void PrepareGoogleTiles()
        {
            EnsureLoaded();
            var folder = Path.GetDirectoryName(typeof(MapRuntime).Assembly.Location);
            if (string.IsNullOrEmpty(folder)) folder = Path.GetDirectoryName(typeof(Osr).Assembly.Location);
            var share = Path.Combine(folder, "gdal", "share");
            const string grid = "egm08_25.gtx";
            var gridRoot = folder;
            if (!File.Exists(Path.Combine(share, grid)))
            {
                var packages = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "McNeel", "Rhinoceros", "packages");
                gridRoot = null;
                foreach (var version in new[] { "9.0", "8.0" })
                {
                    var heron = Path.Combine(packages, version, "Heron");
                    if (!Directory.Exists(heron)) continue;
                    var installs = Directory.GetDirectories(heron);
                    Array.Sort(installs, StringComparer.OrdinalIgnoreCase);
                    gridRoot = Array.FindLast(installs, d => File.Exists(Path.Combine(d, "gdal", "share", grid)));
                    if (gridRoot != null) break;
                }
                if (gridRoot == null)
                    throw new FileNotFoundException("Google Tiles requires the EGM2008 height grid. Install Heron or place egm08_25.gtx in " + share);
            }
            Osr.SetPROJSearchPaths(new[] { share, gridRoot, Path.Combine(gridRoot, "gdal", "share") });
        }

        private static bool Initialize()
        {
            // Rhino's AppContext.BaseDirectory is the host, not the GHA directory.
            var location = typeof(MapRuntime).Assembly.Location;
            if (string.IsNullOrEmpty(location)) location = typeof(Osr).Assembly.Location;
            if (string.IsNullOrEmpty(location))
                throw new InvalidOperationException("Load Ptarmigan from disk to locate its GDAL folder.");
            string root = Path.Combine(Path.GetDirectoryName(location), "gdal");
            string native = Path.Combine(root, Environment.Is64BitProcess ? "x64" : "x86");
            string share = Path.Combine(root, "share");
            if (!File.Exists(Path.Combine(share, "proj.db")))
                throw new FileNotFoundException("Missing GDAL projection database in " + share);

            // Keep the wrappers loaded for the lifetime of their native callbacks.
            // Search each DLL's own directory for dependencies without changing Rhino's PATH.
            const uint dllLoadDir = 0x100, system32 = 0x800;
            foreach (var name in new[] { "gdalconst_wrap", "gdal_wrap", "ogr_wrap", "osr_wrap" })
            {
                var path = Path.Combine(native, name + ".dll");
                if (LoadLibraryEx(path, IntPtr.Zero, dllLoadDir | system32) == IntPtr.Zero)
                {
                    var error = new Win32Exception(Marshal.GetLastWin32Error());
                    throw new DllNotFoundException("Cannot load " + path + ": " + error.Message, error);
                }
            }
            Gdal.SetConfigOption("GDAL_DATA", Path.Combine(root, "data"));
            Osr.SetPROJSearchPaths(new[] { share });
            Gdal.AllRegister();
            Ogr.RegisterAll();
            return true;
        }
    }
}
