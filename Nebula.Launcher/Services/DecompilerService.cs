using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nebula.Launcher.ViewModels.Popup;
using Nebula.Shared;
using Nebula.Shared.FileApis;
using Nebula.Shared.Models;
using Nebula.Shared.Services;
using Nebula.Shared.Services.Logging;

namespace Nebula.Launcher.Services;

[ConstructGenerator, ServiceRegister]
public sealed partial class DecompilerService
{
    [GenerateProperty] private PopupMessageService PopupMessageService {get;}
    [GenerateProperty] private ViewHelperService ViewHelperService {get;}
    [GenerateProperty] private ContentService ContentService {get;}
    [GenerateProperty] private FileService FileService {get;}
    [GenerateProperty] private EngineService EngineService {get;}
    [GenerateProperty] private DebugService DebugService {get;}
    [GenerateProperty] private ApplicationResolverService ApplicationResolverService {get;}
    
    private ILogger _logger;

    public void OpenServerDecompiler(RobustUrl url, CancellationToken cancellationToken)
    {
        Task.Run(async () =>
        {
            var myTempDir = FileService.EnsureTempDir(out var tmpDir);

            using var loadingHandler = ViewHelperService.GetViewModel<LoadingContextViewModel>();
            PopupMessageService.Popup(loadingHandler);
            using var loadingEntry = loadingHandler.CreateContextEntry();

            var buildInfo =
                await ContentService.GetBuildInfo(url, cancellationToken);
            var engine = await EngineService.EnsureEngine(buildInfo.BuildInfo.Build.EngineVersion, loadingEntry,
                cancellationToken);
            if (engine is null)
                throw new Exception("Engine version not found: " + buildInfo.BuildInfo.Build.EngineVersion);

            foreach (var file in engine.AllFiles)
            {
                if (!file.Contains(".dll") || !engine.TryOpen(file, out var stream)) continue;
                myTempDir.Save(file, stream);
                await stream.DisposeAsync();
            }

            var hashApi = await ContentService.GetAllItems(buildInfo, loadingEntry, cancellationToken);

            if (hashApi is HashApi hash)
            {
                var missingDll = hash
                    .GetFilter()
                    .WithExt(".dll")
                    .WithMissingFiles()
                    .GetFiltered();

                await ContentService.DownloadConcurrently(missingDll, hash, loadingEntry, cancellationToken);
            }

            foreach (var file in hashApi.AllFiles)
            {
                if (!file.Contains(".dll") || !hashApi.TryOpen(file, out var stream)) continue;
                myTempDir.Save(Path.GetFileName(file), stream);
                await stream.DisposeAsync();
            }

            _logger.Log("File extracted. " + tmpDir);

            await OpenDecompiler(string.Join(' ', myTempDir.AllFiles.Select(f => Path.Join(tmpDir, f))) + " --newinstance",
                loadingEntry.CreateLoadingContext(new FileLoadingFormater()), cancellationToken);
        }, cancellationToken);
    }
    
    private async Task OpenDecompiler(string arguments, ILoadingHandler loadingHandler, CancellationToken cancellationToken)
    {
        await ApplicationResolverService.RunApplication(LauncherConVar.ILSpyApplicationInfo, [arguments], loadingHandler, cancellationToken);
    }

    private void Initialise()
    {
        _logger = DebugService.GetLogger(this);
    }
    private void InitialiseInDesignMode(){}
}