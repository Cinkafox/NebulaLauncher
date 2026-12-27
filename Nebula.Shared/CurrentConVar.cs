using Nebula.Shared.Configurations;
using Nebula.Shared.Models;
using Nebula.Shared.Services;
using Nebula.SharedModels;

namespace Nebula.Shared;

public static class CurrentConVar
{
    public static readonly ConVar<string[]> EngineManifestUrl =
        ConVarBuilder.Build<string[]>("engine.manifestUrl", [
            "https://robust-builds.cdn.spacestation14.com/manifest.json", 
            "https://robust-builds.fallback.cdn.spacestation14.com/manifest.json"
        ]);

    public static readonly ConVar<string[]> EngineModuleManifestUrl =
        ConVarBuilder.Build<string[]>("engine.moduleManifestUrl", 
        [
            "https://robust-builds.cdn.spacestation14.com/modules.json",
            "https://robust-builds.fallback.cdn.spacestation14.com/modules.json"
        ]);

    public static readonly ConVar<int> ManifestDownloadProtocolVersion =
        ConVarBuilder.Build("engine.manifestDownloadProtocolVersion", 1);

    public static readonly ConVar<string> RobustAssemblyName =
        ConVarBuilder.Build("engine.robustAssemblyName", "Robust.Client");

    public static readonly ConVar<Dictionary<string, EngineVersionInfo>> EngineManifestBackup =
        ConVarBuilder.Build<Dictionary<string, EngineVersionInfo>>("engine.manifest.backup");
    public static readonly ConVar<ModulesInfo> ModuleManifestBackup =
        ConVarBuilder.Build<ModulesInfo>("module.manifest.backup");
    public static readonly ConVar<Dictionary<string, string>> ServerManifestHash = 
        ConVarBuilder.Build<Dictionary<string, string>>("server.manifest.hash",[]);
    
    public static readonly ConVar<ApplicationRuntimeInfo> DotnetApplicationInfo = ConVarBuilder.Build<ApplicationRuntimeInfo>("dotnet.application.info", 
        new ApplicationRuntimeInfo(
            "10.0.2",
            new(){
                {"win-x64", "https://builds.dotnet.microsoft.com/dotnet/Runtime/10.0.2/dotnet-runtime-10.0.2-win-x64.zip"},
                {"win-x86", "https://builds.dotnet.microsoft.com/dotnet/Runtime/10.0.2/dotnet-runtime-10.0.2-win-x86.zip"},
                {"linux-x64", "https://builds.dotnet.microsoft.com/dotnet/Runtime/10.0.2/dotnet-runtime-10.0.2-linux-x64.tar.gz"}
            },
            "dotnet"
        ));
    
    public static readonly ConVar<int> ContentDownloadConcurrently = ConVarBuilder.Build<int>("engine.contentDownloadConcurrently", 3);

    public static readonly ConVar<Dictionary<string, string>> DnsResolveIps =
        ConVarBuilder.Build("engine.dnsResolveIps", new Dictionary<string, string>
        {
            // TODO: Узнать настоящие айпишники первых двух адресов.
            // На данный момент они спрятаны за CloudFlare, который не позволяет сделать такие приколы с проксированием шифрованного трафика.
            //{"robust-builds.cdn.spacestation14.com","92.63.189.61"},
            //{"auth.spacestation14.com","92.63.189.61"},
            //{"hub.spacestation14.com","92.63.189.61"},
            //{"robust-builds.playss14.com","92.63.189.61"},
        });
}
