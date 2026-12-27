using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace Nebula.Launcher.Utils;

public static class AppInfoHelper
{
    public static (string ExecutablePath, List<string> BaseArguments) GetApplicationLaunchInfo()
    {
        var exePath = ResolveProcessPath();
        var baseArgs = new List<string>();

        if (IsDotnetHost(exePath))
        {
            var assemblyPath = ResolveManagedAssemblyPath();
            if (string.IsNullOrEmpty(assemblyPath))
            {
                throw new InvalidOperationException(
                    "Unable to determine the path to the managed assembly (.dll).");
            }

            baseArgs.Add(assemblyPath);
        }

        return (exePath, baseArgs);
    }

    private static string ResolveProcessPath()
    {
        var path = Environment.ProcessPath;

        if (string.IsNullOrEmpty(path))
        {
            try { path = Process.GetCurrentProcess().MainModule?.FileName; }
            catch { /** Crap **/ }
        }

        if (string.IsNullOrEmpty(path))
        {
            throw new InvalidOperationException("Unable to determine the path to the executable file.");
        }

        return Path.GetFullPath(path);
    }

    private static bool IsDotnetHost(string executablePath) =>
        Path.GetFileNameWithoutExtension(executablePath)
            .Equals("dotnet", StringComparison.OrdinalIgnoreCase); 

    private static string? ResolveManagedAssemblyPath()
    {
        var args = Environment.GetCommandLineArgs();
        
        if (args.Length > 0 && args[0].EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            var fromArgs = MakeAbsolute(args[0]);
            if (File.Exists(fromArgs))
                return fromArgs;
        }
        
        var location = Assembly.GetEntryAssembly()?.Location;
        if (!string.IsNullOrEmpty(location))
            return Path.GetFullPath(location);

        var name = Assembly.GetEntryAssembly()?.GetName().Name;
        if (!string.IsNullOrEmpty(name))
        {
            var candidate = Path.Combine(AppContext.BaseDirectory, name + ".dll");
            if (File.Exists(candidate))
                return Path.GetFullPath(candidate);
        }

        return null;
    }

    private static string MakeAbsolute(string path)
    {
        var full = Path.GetFullPath(path);
        if (File.Exists(full))
            return full;

        var fromBaseDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, path));
        return File.Exists(fromBaseDir) ? fromBaseDir : full;
    }
}