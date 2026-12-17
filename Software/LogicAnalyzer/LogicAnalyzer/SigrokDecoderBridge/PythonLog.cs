using System;
using System.IO;

namespace LogicAnalyzer.SigrokDecoderBridge
{
    /// <summary>
    /// Python initialization log. Written next to the executable, or to the temp folder if that
    /// location is not writable. Logging never throws, so it cannot break the initialization.
    /// </summary>
    public static class PythonLog
    {
        const string FileName = "PythonInitLog.txt";

        static string? logFile;

        public static void Write(string message)
        {
            string line = $"{DateTime.Now.ToShortDateString()} {DateTime.Now.ToShortTimeString()} -> {message}" + Environment.NewLine;

            if (logFile != null)
            {
                if (TryAppend(logFile, line))
                    return;

                logFile = null;
            }

            foreach (var candidate in new[] { Path.Combine(AppContext.BaseDirectory, FileName), Path.Combine(Path.GetTempPath(), FileName) })
            {
                if (TryAppend(candidate, line))
                {
                    logFile = candidate;
                    return;
                }
            }
        }

        static bool TryAppend(string file, string line)
        {
            try
            {
                File.AppendAllText(file, line);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
