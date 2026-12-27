using System.Text.Json.Serialization;

namespace Nebula.SharedModels;

public record struct ApplicationRuntimeInfo(
    [property: JsonPropertyName("version")] string RuntimeVersion,
    [property: JsonPropertyName("runtimes")] Dictionary<string, string> RuntimeOS,
    [property: JsonPropertyName("name")] string ApplicationName);
    
public static class LauncherManifestEntryHelper
{
    public static string GetFullPath(this ApplicationRuntimeInfo runtimeInfo)
    {
        return Path.Join(AppDataPath.RootPath,
            $"{runtimeInfo.ApplicationName}.{runtimeInfo.RuntimeVersion}",
            ApplicationUrlHelper.GetRuntimeIdentifier());
    }

    public static string GetExecutePath(this ApplicationRuntimeInfo runtimeInfo )
    {
        return Path.Join(GetFullPath(runtimeInfo),
            $"{runtimeInfo.ApplicationName}{ApplicationUrlHelper.GetExtension()}");
    }
}