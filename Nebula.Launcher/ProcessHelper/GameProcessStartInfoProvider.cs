using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Nebula.Launcher.Utils;
using Nebula.Launcher.ViewModels.Pages;
using Nebula.Shared;
using Nebula.Shared.Models;

namespace Nebula.Launcher.ProcessHelper;

[ServiceRegister(isSingleton:false)]
public sealed class GameProcessStartInfoProvider(AccountInfoViewModel accountInfoViewModel) : 
    IProcessStartInfoProvider
{
    private string? _publicKey;
    private RobustUrl _address = default!;
    
    public GameProcessStartInfoProvider WithBuildInfo(string publicKey, RobustUrl address)
    {
        _publicKey = publicKey;
        _address = address;

        return this;
    }

    public async Task<ProcessStartInfo> PrepareAndGetProcessStartInfo(CancellationToken cancellationToken = default)
    {
        var appInfo = AppInfoHelper.GetApplicationLaunchInfo();
        var baseStart = new ProcessStartInfo
        {
            FileName = appInfo.ExecutablePath,
            Arguments = string.Join(' ', appInfo.BaseArguments),
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8
        };
        
        var authProv = accountInfoViewModel.Credentials.Value;
        if(authProv is null) 
            throw new Exception("No credentials provided for starting process");

        baseStart.EnvironmentVariables["ROBUST_AUTH_USERID"] = authProv.UserId.ToString();
        baseStart.EnvironmentVariables["ROBUST_AUTH_TOKEN"] = authProv.Token.Token;
        baseStart.EnvironmentVariables["ROBUST_AUTH_SERVER"] = authProv.AuthServer;
        baseStart.EnvironmentVariables["AUTH_LOGIN"] = authProv.Login;
        baseStart.EnvironmentVariables["ROBUST_AUTH_PUBKEY"] = _publicKey;
        baseStart.EnvironmentVariables["GAME_URL"] = _address.ToString();
        
        return baseStart;
    }
}