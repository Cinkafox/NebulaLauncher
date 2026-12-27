using System.Collections.Generic;
using System.Globalization;
using Nebula.Launcher.Models;
using Nebula.Launcher.Models.Auth;
using Nebula.Shared.ConfigMigrations;
using Nebula.Shared.Configurations;
using Nebula.Shared.Configurations.Migrations;
using Nebula.Shared.Services;
using Nebula.SharedModels;

namespace Nebula.Launcher;

public static class LauncherConVar
{
    public static readonly ConVar<bool> DoMigration =
        ConVarBuilder.Build("migration.doMigrate", true);
    
    public static readonly ConVar<string[]> AuthProfiles =
        ConVarBuilder.BuildWithMigration<string[]>("auth.profiles.v4", 
            MigrationQueueBuilder.Instance
                .With(new ProfileMigrationV2("auth.profiles.v2","auth.profiles.v4"))
                .With(new ProfileMigrationV3V4("auth.profiles.v3","auth.profiles.v4"))
                .Build(), 
            []);

    public static readonly ConVar<AuthTokenCredentials?> AuthCurrent =
        ConVarBuilder.Build<AuthTokenCredentials?>("auth.current.v2");
    
    public static readonly ConVar<string[]> Favorites =
        ConVarBuilder.Build<string[]>("server.favorites", []);
    
    public static readonly ConVar<Dictionary<string,string>> ServerCustomNames = 
        ConVarBuilder.Build<Dictionary<string,string>>("server.names", []);
    
    public static readonly ConVar<AuthServerCredentials[]> AuthServers = 
        ConVarBuilder.Build<AuthServerCredentials[]>("launcher.authServers", [
        new AuthServerCredentials(
            "WizDen", 
            [
                "https://auth.spacestation14.com/",
                "https://auth.fallback.spacestation14.com/",
            ]),
        new AuthServerCredentials(
            "SimpleStation", 
            [
                "https://auth.simplestation.org/",
            ])
    ]);

    public static readonly ConVar<string[]> AcceptedPrivacyPolicies =
        ConVarBuilder.Build<string[]>("launcher.accepted_privacy_policies", []);
    
    public static readonly ConVar<ServerHubRecord[]> Hub = ConVarBuilder.Build<ServerHubRecord[]>("launcher.hub.v2", [
        new ServerHubRecord("WizDen", "https://hub.spacestation14.com/api/servers"),
    ]);

    public static readonly ConVar<string> CurrentLang = ConVarBuilder.Build<string>("launcher.language", CultureInfo.CurrentCulture.Name);
    
    
    public static readonly ConVar<ApplicationRuntimeInfo> ILSpyApplicationInfo = ConVarBuilder.Build<ApplicationRuntimeInfo>("decompiler.application.info", 
        new ApplicationRuntimeInfo(
            "11",
            new(){
                {"win-x64", "https://github.com/icsharpcode/ILSpy/releases/download/v11.3/ILSpy_windows_selfcontained_11.3.0.10298-x64.zip"},
                {"linux-x64", "https://github.com/icsharpcode/ILSpy/releases/download/v11.3/ILSpy_linux-x64_11.3.0.10298.zip"}
            },
            "ILSpy"
        ));
}
