using System;
using System.Collections.Generic;

namespace Nebula.Launcher.Utils;

public static class AppInfoHelper
{
    public static (string ExecutablePath, List<string> BaseArguments) GetApplicationLaunchInfo()
    {
        var exePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exePath))
        {
            throw new InvalidOperationException("Unable to determine the path to the executable file.");
        }

        var baseArgs = new List<string>();
        var currentArgs = Environment.GetCommandLineArgs();
        
        if (currentArgs.Length > 0 && currentArgs[0].EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            baseArgs.Add(currentArgs[0]);
        }

        return (exePath, baseArgs);
    }
}