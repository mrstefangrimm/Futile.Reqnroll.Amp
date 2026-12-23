using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Conditions;
using FlaUI.Core.Tools;
using FlaUI.UIA2;
using FlaUI.UIA3;
using Microsoft.Extensions.Options;

namespace Reqnroll.Amp;

public class FlaUIDriverBase : AmpDriver<Window>, IDisposable
{
    private Application? _application;
    private AutomationBase? _automation;
    private bool _disposed;

    public FlaUIDriverBase(IOptions<AmpSettings> appSettings, IDriverInstanceFactory<Window>? instanceFactory) : base(appSettings, instanceFactory) { }

    public ConditionFactory Get => _lazyInstance.Value.Automation.ConditionFactory;
    public Window[] Stubs
    {
        get
        {
            var automation = _lazyInstance.Value.Automation;
            if (_application == null)
            {
                throw new InvalidOperationException("Stubs is only available when the application was launched by FlaUIDriver.");
            }
            return _application.GetAllTopLevelWindows(automation);
        }
    }

    protected override Window LaunchProfile()
    {
        if (_instanceFactory != null)
        {
            return _instanceFactory.Create();
        }

        var flaUi = _appSettings.Value.FlaUi ?? throw new InvalidOperationException("No FlaUI section defined in reqnroll.ampsettings.json.");
        var settings = flaUi.Settings ?? throw new InvalidOperationException("No FlaUI settings defined in reqnroll.ampsettings.json.");

        _automation = settings.UIA switch
        {
            FlaUIA.UIA2 => new UIA2Automation(),
            FlaUIA.UIA3 => new UIA3Automation(),
            _ => throw new InvalidOperationException($"Invalid FlaUI Automation {settings.UIA}."),
        };

        try
        {
            var profile = GetLaunchProfile(flaUi.Profiles, _launchProfileName);

            if (string.IsNullOrWhiteSpace(profile.App))
            {
                throw new InvalidOperationException($"Invalid or missing App for FlaUI profile '{_launchProfileName}'.");
            }

            if (profile.Launch == LaunchCommand.Exe)
            {
                _application = Application.Launch(profile.App, _launchArguments ?? profile.Arguments ?? string.Empty);
            }
            else if (profile.Launch == LaunchCommand.StoreApp)
            {
                _application = Application.LaunchStoreApp(profile.App, _launchArguments ?? profile.Arguments ?? string.Empty);
            }
            else
            {
                throw new InvalidOperationException($"Invalid FlaUI launch command {profile.Launch}.");
            }

            var mainWindow = _application!.GetMainWindow(_automation)!;

            if (profile.Position != null)
            {
                if (!mainWindow.Patterns.Transform.IsSupported || !mainWindow.Patterns.Transform.Pattern.CanMove)
                    throw new InvalidOperationException("profile.position is not supported");
                mainWindow.Patterns.Transform.Pattern.Move(profile.Position.X, profile.Position.Y);
            }

            if (profile.Size != null)
            {
                if (!mainWindow.Patterns.Transform.IsSupported || !mainWindow.Patterns.Transform.Pattern.CanResize)
                    throw new InvalidOperationException("profile.size is not supported");
                mainWindow.Patterns.Transform.Pattern.Resize(profile.Size.Width, profile.Size.Height);
            }

            return mainWindow;
        }
        catch
        {
            CloseResources();
            throw;
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed || !disposing)
        {
            return;
        }

        _disposed = true;
        CloseResources();
    }

    private void CloseResources()
    {
        var application = _application;
        _application = null;
        var automation = _automation;
        _automation = null;

        try
        {
            if (application != null)
            {
                try
                {
                    application.Close();
                    Retry.WhileFalse(() => application.HasExited, TimeSpan.FromSeconds(2), ignoreException: true);
                }
                finally
                {
                    application.Dispose();
                }
            }
        }
        finally
        {
            automation?.Dispose();
        }
    }
}

public sealed class FlaUIDriver : FlaUIDriverBase
{
    public FlaUIDriver(IOptions<AmpSettings> appSettings) : base(appSettings, null) { }
    public FlaUIDriver(IOptions<AmpSettings> appSettings, IDriverInstanceFactory<Window> instanceFactory) : base(appSettings, instanceFactory) { }
}

public sealed class FlaUIDriver<N> : FlaUIDriverBase
{
    public FlaUIDriver(IOptions<AmpSettings> appSettings) : base(appSettings, null) { }
    public FlaUIDriver(IOptions<AmpSettings> appSettings, IDriverInstanceFactory<Window> instanceFactory) : base(appSettings, instanceFactory) { }
}
