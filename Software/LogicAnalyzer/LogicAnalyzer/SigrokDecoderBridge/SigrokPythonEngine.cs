using LogicAnalyzer.SigrokDecoderBridge;
using Python.Runtime;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SigrokDecoderBridge
{
    internal static class SigrokPythonEngine
    {
        public static string BasePath
        {
            get
            {
                return Path.GetFullPath(Path.GetDirectoryName(typeof(SigrokPythonEngine).GetTypeInfo().Assembly.Location) ?? ".");
            }
        }

        public static string DecoderPath
        {
            get
            {
                return Path.Combine(BasePath, "decoders");
            }
        }

        public static string BundledPythonPath
        {
            get
            {
                return Path.Combine(BasePath, "python");
            }
        }

        //Python versions supported by the pythonnet version in use (3.0.x supports 3.7 - 3.13)
        const int MinSupportedMinor = 7;
        const int MaxSupportedMinor = 13;

        static bool initialized = false;

        public static bool EnsureInitialized()
        {
            if (!initialized)
            {
                try
                {
                    Log("Initializing python system...");

                    string? pythonPath = "";
                    BundledPython? bundled = null;

                    string cfgFile = Path.Combine(BasePath, "python.cfg");
                    if (File.Exists(cfgFile))
                    {
                        Log("Reading python path from config file...");
                        pythonPath = File.ReadAllText(cfgFile).Trim();
                        Log($"Stablished path: {pythonPath}");
                    }
                    else if ((bundled = BundledPython.Find(BundledPythonPath)) != null)
                    {
                        pythonPath = bundled.LibraryPath;
                        Log($"Using bundled python: {pythonPath}");
                    }
                    else
                    {
                        Log("Initializing python installation detection...");
                        PythonInstallation py = new PythonInstallation("python");
                        PythonInstallation py3 = new PythonInstallation("python3");

                        var validInstallations = new[] { py, py3 }
                            .Where(p => p.Success && p.MajorVersion == 3 && p.MinorVersion >= MinSupportedMinor && p.MinorVersion <= MaxSupportedMinor)
                            .ToArray();

                        Log("Valid installations found: " + validInstallations.Length);

                        if (validInstallations.Length > 0)
                        {
                            var selectedVersion = validInstallations.OrderByDescending(p => p.MinorVersion).First();
                            pythonPath = selectedVersion.Path;
                            Log($"Selected version: {selectedVersion.MajorVersion}.{selectedVersion.MinorVersion}");
                            Log($"Stablished path: {selectedVersion.Path}");
                        }
                        else
                        {
                            Log($"No supported python installation found (3.{MinSupportedMinor} - 3.{MaxSupportedMinor}), aborting startup.");
                            return false;
                        }

                    }

                    if (string.IsNullOrWhiteSpace(pythonPath))
                    {
                        Log("Python library not found, aborting startup.");
                        return false;
                    }

                    Log($"Initializing decoders...");
                    //Ensure the decode script is in place

                    EnsureDecodeScript();


                    Runtime.PythonDLL = pythonPath;

                    if (bundled != null)
                    {
                        //Make the embedded runtime self-contained: ignore PYTHONHOME/PYTHONPATH/._pth
                        //and use only the bundled standard library
                        bundled.PreloadDependencies();
                        PythonEngine.PythonHome = bundled.Home;
                        PythonEngine.PythonPath = string.Join(Path.PathSeparator, bundled.SearchPaths.Append(DecoderPath));
                        Log($"Python home: {bundled.Home}");
                        Log($"Python path: {PythonEngine.PythonPath}");
                    }


                    PythonEngine.Initialize();

                    dynamic os = Py.Import("os");
                    dynamic sys = Py.Import("sys");
                    sys.path.append(DecoderPath);

                    //Keep compiled bytecode out of the installation folder (may be read-only, and
                    //would be left behind on uninstall)
                    try
                    {
                        sys.pycache_prefix = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LogicAnalyzer", "pycache");
                    }
                    catch (Exception ex)
                    {
                        Log($"Cannot set pycache prefix: {ex.Message}");
                    }

                    initialized = true;

                    Log($"Python initialization completed.");

                    return true;
                }
                catch(Exception ex) 
                {
                    Log($"Error initializing python engine: {ex.Message} - {ex.StackTrace}");

                    if (ex.InnerException != null)
                        Log($"Inner exception: {ex.InnerException.Message} - {ex.InnerException.StackTrace}");

                    return false;
                }
            }

            return true;
        }

        //Writes the embedded sigrokdecode.py to the decoders folder only if it is missing or outdated,
        //so a read-only installation folder works when the file is already in place
        private static void EnsureDecodeScript()
        {
            byte[] script;

            using (var stream = Assembly
                .GetExecutingAssembly()
                .GetManifestResourceStream($"LogicAnalyzer.SigrokDecoderBridge.sigrokdecode.py")!)
            using (var mem = new MemoryStream())
            {
                stream.CopyTo(mem);
                script = mem.ToArray();
            }

            string target = Path.Combine(DecoderPath, "sigrokdecode.py");

            if (File.Exists(target) && File.ReadAllBytes(target).AsSpan().SequenceEqual(script))
                return;

            try
            {
                File.WriteAllBytes(target, script);
            }
            catch (Exception ex) when (File.Exists(target))
            {
                Log($"Cannot update {target} ({ex.Message}), using the existing file.");
            }
        }

        private static void Log(string message)
        {
            PythonLog.Write(message);
        }

        public static void EnsureDestroyed()
        {
            if (!initialized)
                return;

            PythonEngine.Shutdown();
        }

    }
}
