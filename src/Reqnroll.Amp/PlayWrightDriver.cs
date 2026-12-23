using Microsoft.Extensions.Options;
using Microsoft.Playwright;

namespace Reqnroll.Amp;

public class PlayWrightDriverBase : AmpDriver<Task<IPage>>, IDisposable, IAsyncDisposable
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private IBrowserContext? _context;
    private IPage? _homePage;
    private bool _disposed;

    public PlayWrightDriverBase(IOptions<AmpSettings> appSettings, IDriverInstanceFactory<Task<IPage>>? instanceFactory) : base(appSettings, instanceFactory) { }

    protected override async Task<IPage> LaunchProfile()
    {
        if (_instanceFactory != null)
        {
            return await _instanceFactory.Create();
        }

        var apiSettings = _appSettings.Value.Playwright ?? throw new InvalidOperationException("No Playwright section defined in reqnroll.ampsettings.json.");
        var profile = GetLaunchProfile(apiSettings.Profiles, _launchProfileName);

        var url = _launchArguments ?? profile.Url;
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new InvalidOperationException($"Invalid or missing Url for Playwright profile '{_launchProfileName}'.");
        }

        var args = new List<string>();
        ViewportSize? viewPortSize = null;
        if (profile.Position != null)
        {
            args.Add($"--window-position={profile.Position.X},{profile.Position.Y}");
        }
        if (profile.Size != null)
        {
            args.Add($"--window-size={profile.Size.Width},{profile.Size.Height}");
            viewPortSize = ViewportSize.NoViewport;
        }

        try
        {
            _playwright = await Playwright.CreateAsync();
            _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = profile.Headless,
                SlowMo = profile.SlowMo,
                ExecutablePath = profile.ChromeExecutablePath,
                Args = args
            });

            _context = await _browser.NewContextAsync(new BrowserNewContextOptions
            {
                ViewportSize = viewPortSize
            });

            _homePage = await _context.NewPageAsync();

            await _homePage.GotoAsync(url);

            return _homePage;
        }
        catch
        {
            await CloseResourcesAsync().ConfigureAwait(false);
            throw;
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await CloseResourcesAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed || !disposing)
        {
            return;
        }

        _disposed = true;
        Task.Run(() => CloseResourcesAsync().AsTask()).Wait(TimeSpan.FromSeconds(10));
    }

    private async ValueTask CloseResourcesAsync()
    {
        var homePage = _homePage;
        _homePage = null;
        var context = _context;
        _context = null;
        var browser = _browser;
        _browser = null;
        var playwright = _playwright;
        _playwright = null;

        try
        {
            if (homePage != null && !homePage.IsClosed)
            {
                await homePage.CloseAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            try
            {
                if (context != null)
                {
                    await context.CloseAsync().ConfigureAwait(false);
                }
            }
            finally
            {
                try
                {
                    if (browser != null)
                    {
                        await browser.CloseAsync().ConfigureAwait(false);
                    }
                }
                finally
                {
                    playwright?.Dispose();
                }
            }
        }
    }
}

public sealed class PlayWrightDriver : PlayWrightDriverBase
{
    public PlayWrightDriver(IOptions<AmpSettings> appSettings) : base(appSettings, null) { }
    public PlayWrightDriver(IOptions<AmpSettings> appSettings, IDriverInstanceFactory<Task<IPage>> instanceFactory) : base(appSettings, instanceFactory) { }
}

public sealed class PlayWrightDriver<N> : PlayWrightDriverBase
{
    public PlayWrightDriver(IOptions<AmpSettings> appSettings) : base(appSettings, null) { }
    public PlayWrightDriver(IOptions<AmpSettings> appSettings, IDriverInstanceFactory<Task<IPage>> instanceFactory) : base(appSettings, instanceFactory) { }
}
