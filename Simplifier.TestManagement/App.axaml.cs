using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Simplifier.TestManagement.Services;
using Simplifier.TestManagement.Validators;
using Simplifier.TestManagement.ViewModels;
using Simplifier.TestManagement.Views;
using SukiUI.Dialogs;
using SukiUI.Toasts;

namespace Simplifier.TestManagement;

using System;
using System.Threading.Tasks;

using Avalonia.Threading;

using Simplifier.Serilog;

public partial class App : Application
{
    private static readonly LoggerDetail myLogger = new LoggerDetail(typeof(App));
    
    public override void Initialize()
    {
        HookGlobalExceptionHandlers();
        AvaloniaXamlLoader.Load(this);
    }

    private static void HookGlobalExceptionHandlers()
    {
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                using var aLogger = new LogScope(myLogger, "UnhandledException");
                aLogger.Fatal(e.ExceptionObject as Exception, "Unhandled Exception Caught");
            };

        TaskScheduler.UnobservedTaskException += (s, e) =>
            {
#if RELEASE
                e.SetObserved();
#endif
                using var aLogger = new LogScope(myLogger, "UnobservedTaskException");
                aLogger.Fatal(e.Exception, "Task Exception Caught");
            };

        Dispatcher.UIThread.UnhandledException += (s, e) => 
            {
#if RELEASE
                e.Handled = true;
#endif
                using var aLogger = new LogScope(myLogger, "UIUnhandledException");
                aLogger.Fatal(e.Exception, "UI Thread Exception Caught");
            };
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var collection = new ServiceCollection();
        collection.AddCommonServices();
        var services = collection.BuildServiceProvider();
        TestModelDuplicateHandler.SharedContext = services.GetRequiredService<ISharedContext>();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow(services.GetRequiredService<ISukiToastManager>(), services.GetRequiredService<ISukiDialogManager>())
            {
                DataContext = services.GetRequiredService<MainWindowViewModel>()
            };
            
            services.GetRequiredService<IViewNavigation>().Navigate(null, services.GetRequiredService<WelcomeToSSTMViewModel>());
        }

        base.OnFrameworkInitializationCompleted();
    }
}