using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace LogicAnalyzer.SigrokDecoderBridge
{
    /// <summary>
    /// Python runtime shipped with the application in the "python" folder next to the executable.
    /// Windows: contents of the official embeddable package (python3XX.dll + python3XX.zip + .pyd files).
    /// Linux/macOS: python-build-standalone install (lib/libpython3.X.so|dylib + lib/python3.X).
    /// </summary>
    public class BundledPython
    {
        public string Home { get; }
        public string LibraryPath { get; }
        public string[] SearchPaths { get; }

        private BundledPython(string home, string libraryPath, string[] searchPaths)
        {
            Home = home;
            LibraryPath = libraryPath;
            SearchPaths = searchPaths;
        }

        public static BundledPython? Find(string home)
        {
            if (!Directory.Exists(home))
                return null;

            if (OperatingSystem.IsWindows())
            {
                //python3XX.dll, not python3.dll (stable ABI forwarder)
                var dll = Directory.GetFiles(home, "python3*.dll")
                    .FirstOrDefault(f => Regex.IsMatch(Path.GetFileName(f), @"^python3\d+\.dll$", RegexOptions.IgnoreCase));

                if (dll == null)
                    return null;

                var name = Path.GetFileNameWithoutExtension(dll);

                var paths = new[]
                {
                    Path.Combine(home, name + ".zip"),
                    home,
                    Path.Combine(home, "Lib"),
                    Path.Combine(home, "DLLs")
                }.Where(p => File.Exists(p) || Directory.Exists(p)).ToArray();

                return new BundledPython(home, dll, paths);
            }

            var libDir = Path.Combine(home, "lib");

            if (!Directory.Exists(libDir))
                return null;

            string pattern = OperatingSystem.IsMacOS() ? @"^libpython(3\.\d+)\.dylib$" : @"^libpython(3\.\d+)\.so(\.1\.0)?$";

            var lib = Directory.GetFiles(libDir, "libpython3.*")
                .Select(f => new { File = f, Match = Regex.Match(Path.GetFileName(f), pattern) })
                .Where(f => f.Match.Success)
                .OrderBy(f => f.File.Length)
                .FirstOrDefault();

            if (lib == null)
                return null;

            var stdLib = Path.Combine(libDir, "python" + lib.Match.Groups[1].Value);

            return new BundledPython(home, lib.File, new[] { stdLib, Path.Combine(stdLib, "lib-dynload") });
        }

        /// <summary>
        /// The Windows loader does not search the folder of python3XX.dll for its own dependencies
        /// (VC runtime), so load them beforehand in case they are not installed system-wide.
        /// </summary>
        public void PreloadDependencies()
        {
            if (!OperatingSystem.IsWindows())
                return;

            foreach (var dep in Directory.GetFiles(Home, "vcruntime140*.dll"))
                NativeLibrary.TryLoad(dep, out _);
        }
    }
}
