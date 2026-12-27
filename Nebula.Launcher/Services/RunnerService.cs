using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using Nebula.Shared;
using Nebula.Shared.Models;
using Nebula.Shared.Services;
using Nebula.Shared.Services.Logging;
using Nebula.Shared.Utils;
using Nebula.SharedModels;
using Robust.LoaderApi;

namespace Nebula.Launcher.Services;

[ServiceRegister]
public sealed class RunnerService(
    ContentService contentService,
    DebugService debugService,
    ConfigurationService varService,
    EngineService engineService,
    AssemblyService assemblyService, 
    ReflectionService reflectionService, 
    HarmonyService harmonyService)
{
    private ILogger _logger = debugService.GetLogger("RunnerService");
    private bool MetricEnabled = false; //TODO: ADD METRIC THINKS LATER

    public async Task Run(string[] runArgs, RobustBuildInfo buildInfo, IRedialApi redialApi,
        ILoadingHandlerFactory loadingHandler, string? userDataPath = null,
        CancellationToken cancellationToken = default)
    {
        _logger.Log("Start Content!");
        
        var engine = await engineService.EnsureEngine(buildInfo.BuildInfo.Build.EngineVersion, loadingHandler, cancellationToken);

        if (engine is null)
            throw new Exception("Engine version not found: " + buildInfo.BuildInfo.Build.EngineVersion);

        var fileApi = await contentService.EnsureItems(buildInfo, loadingHandler, cancellationToken);

        var extraMounts = new List<ApiMount>
        {
            new(fileApi, "/")
        };

        if (fileApi.TryOpen("manifest.yml", out var stream))
        {
            var modules = ContentManifestParser.ExtractModules(stream);

            foreach (var moduleStr in modules)
            {
                var module =
                    await engineService.EnsureEngineModules(moduleStr, loadingHandler, buildInfo.BuildInfo.Build.EngineVersion);
                if (module is not null)
                    extraMounts.Add(new ApiMount(module, "/"));
            }
            
            await stream.DisposeAsync();
        }
        
        var args = new MainArgs(runArgs, engine, redialApi, extraMounts);

        if (!assemblyService.TryOpenAssembly(varService.GetConfigValue(CurrentConVar.RobustAssemblyName)!, engine,
                out var clientAssembly))
            throw new Exception("Unable to locate Robust.Client.dll in engine build!");
        
        if (!assemblyService.TryGetLoader(clientAssembly, out var loader))
            return;
        
        if(!assemblyService.TryOpenAssembly("Prometheus.NetStandard", engine, out var prometheusAssembly))
            return;
        
        reflectionService.RegisterRobustAssemblies(engine);
        harmonyService.CreateInstance();
        
        IDisposable? metricServer = null;

        if (MetricEnabled)
        {
            MetricsEnabledPatcher.ApplyPatch(reflectionService, harmonyService);
            metricServer = RunHelper.RunMetric(prometheusAssembly);
        }

        if (userDataPath is not null)
        {
            UserDataDirPatcher.UserPath = userDataPath;
            UserDataDirPatcher.ApplyPatch(reflectionService, harmonyService);
        }

        loadingHandler.Dispose();
        await Task.Run(() => loader.Main(args), cancellationToken);
        
        metricServer?.Dispose();
    }
}

public static class MetricsEnabledPatcher
{
    public static void ApplyPatch(ReflectionService reflectionService, HarmonyService harmonyService)
    {
        var harmony = harmonyService.Instance.Harmony;
        
        var targetType = reflectionService.GetType("Robust.Shared.GameObjects.EntitySystemManager");
        var targetMethod = targetType.GetProperty("MetricsEnabled")?.GetGetMethod() ?? 
                           throw new Exception("target method is null.. huh.. do we have patch a right think?");
        
        var prefix = typeof(MetricsEnabledPatcher).GetMethod(nameof(MetricsEnabledGetterPrefix),
            BindingFlags.Static | BindingFlags.NonPublic);
        
        var prefixMethod = new HarmonyMethod(prefix);
        
        harmony.Patch(targetMethod, prefix: prefixMethod);
    }
    
    private static bool MetricsEnabledGetterPrefix(ref bool __result)
    {
        __result = true;
        return false; // Skip original method
    }
}


public static class UserDataDirPatcher
{
    public static string UserPath = "default";
    
    public static void ApplyPatch(ReflectionService reflectionService, HarmonyService harmonyService)
    {
        var harmony = harmonyService.Instance.Harmony;

        var targetType = reflectionService.GetType("Robust.Client.Utility.UserDataDir");
        var targetMethod = targetType.GetMethod(
            "GetRootUserDataDir",
            BindingFlags.Static | BindingFlags.Public
        ) ?? throw new Exception("target method is null");

        var prefix = typeof(UserDataDirPatcher).GetMethod(
            nameof(GetRootUserDataDirPrefix),
            BindingFlags.Static | BindingFlags.NonPublic
        );

        var prefixMethod = new HarmonyMethod(prefix);

        harmony.Patch(targetMethod, prefix: prefixMethod);
    }

    private static bool GetRootUserDataDirPrefix(ref string __result)
    {
        __result = Path.Join(AppDataPath.RootPath, "userData", UserPath);
        return false; 
    }
}

public static class RunHelper
{
    public static IDisposable RunMetric(Assembly prometheusAssembly)
    {
        var metricServerType = prometheusAssembly.GetType("Prometheus.MetricServer");
        var collectorRegistryType = prometheusAssembly.GetType("Prometheus.CollectorRegistry");
        
        var ctor = metricServerType!.GetConstructor(new Type[]
        {
            typeof(string),
            typeof(int),
            typeof(string),
            collectorRegistryType!,
            typeof(bool)
        });
        
        var hostname = "localhost";
        var port = 51235;
        var url = "metrics/";
        object? registry = null; 
        var useHttps = false;
        
        var metricServerInstance = ctor!.Invoke(new object[] { hostname, port, url, registry!, useHttps });
        metricServerType.GetMethod("Start")!.Invoke(metricServerInstance, BindingFlags.Default, null, null, CultureInfo.CurrentCulture);

        return (IDisposable)metricServerInstance;
    }
}

