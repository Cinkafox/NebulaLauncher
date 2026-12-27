using System;
using System.Threading;
using Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Nebula.Shared;

namespace Nebula.Launcher;

public static class Program
{
    private static Mutex? _mutex;
    public static bool IsNewInstance;
    
    [STAThread]
    public static void Main(string[] args)
    {
        if (Environment.GetEnvironmentVariable("GAME_URL") != null)
        {
            BuildAndRunExecutorApp(args);
            return;
        }
        
        _mutex = new Mutex(true, $"Global\\Nebula.Launcher", out IsNewInstance);
        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
        
        if (IsNewInstance)
            _mutex.ReleaseMutex();
    }

    private static void BuildAndRunExecutorApp(string[] args)
    {
        var services = new ServiceCollection();
        services.AddServices();
        
        var serviceProvider = services.BuildServiceProvider();
        var task = serviceProvider.GetService<RunningApp>()!
            .Run(args);
        task.Wait();
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    private static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
    }
}