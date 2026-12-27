using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using Nebula.Shared.Configurations;
using Nebula.Shared.Models;
using Nebula.Shared.Utils;
using Nebula.SharedModels;

namespace Nebula.Shared.Services;

[ServiceRegister]
public class ApplicationResolverService(DebugService debugService, ConfigurationService configurationService)
{
    private readonly HttpClient _httpClient = new();
    
    public async Task<Process?> RunApplication(ConVar<ApplicationRuntimeInfo> infoCvar, string[] args, 
        ILoadingHandler loadingHandler, CancellationToken cancellationToken = default)
    {
        var entry = await GetApplication(infoCvar, loadingHandler, cancellationToken);
        
        return Process.Start(new ProcessStartInfo
        {
            FileName = entry.GetExecutePath(),
            Arguments = string.Join(" ", args),
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8
        });
    }

    public async Task<ApplicationRuntimeInfo> GetApplication(ConVar<ApplicationRuntimeInfo> infoCvar,
        ILoadingHandler loadingHandler, CancellationToken cancellationToken = default)
    {
        var appEntry = configurationService.GetConfigValue(infoCvar);
        
        if (!File.Exists(appEntry.GetExecutePath()))
            await Download(appEntry, loadingHandler, cancellationToken);

        return appEntry;
    }

    private async Task Download(ApplicationRuntimeInfo runtimeInfo, ILoadingHandler loadingHandler, CancellationToken cancellationToken = default)
    {
        var debugLogger = debugService.GetLogger(this);
        debugLogger.Log($"Downloading {runtimeInfo.ApplicationName} {ApplicationUrlHelper.GetRuntimeIdentifier()}...");

        var url = ApplicationUrlHelper.GetCurrentPlatformAppUrl(runtimeInfo.RuntimeOS);
        
        var fullPath = runtimeInfo.GetFullPath();

        using var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        loadingHandler.SetJobsCount(response.Content.Headers.ContentLength ?? 0);
        await using var stream = await response.Content.ReadAsStreamAsync(loadingHandler, cancellationToken);

        Directory.CreateDirectory(fullPath);

        if (url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            await using var zipArchive = new ZipArchive(stream);
            await zipArchive.ExtractToDirectoryAsync(fullPath, true, cancellationToken);
        }
        else if (url.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)
                 || url.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase))
        {
            TarUtils.ExtractTarGz(stream, fullPath);
        }
        else
        {
            throw new NotSupportedException("Unsupported archive format.");
        }

        debugLogger.Log($"Downloading {runtimeInfo.ApplicationName} complete.");
    }
}