namespace Reqnroll.Amp;

public class AmpSettings
{
    public PlaywrightConfiguration? Playwright { get; set; }
    public WebApiConfiguration? WebApi { get; set; }
    public FlaUIConfiguration? FlaUi { get; set; }
}

public class PlaywrightConfiguration
{
    public Dictionary<string, PlaywrightProfile>? Profiles { get; set; }
}

public class PlaywrightProfile
{
    public string? Url { get; set; }
    public bool Headless { get; set; } = false;
    public int SlowMo { get; set; } = 200;
    public string? ChromeExecutablePath { get; set; }

    public WindowPosition? Position { get; set; }
    public WindowSize? Size { get; set; }
}

public class WebApiConfiguration
{
    public Dictionary<string, WebApiProfile>? Profiles { get; set; }
}

public class WebApiProfile
{
    public string? Url { get; set; }
}

public class FlaUIConfiguration
{
    public FlaUISettings? Settings { get; set; }
    public Dictionary<string, FlaUIProfile>? Profiles { get; set; }
}

public class FlaUISettings
{
    public FlaUIA? UIA { get; set; }
    public ErrorCapturing? Capturing { get; set; }
}

public class FlaUIProfile
{
    public string? App { get; set; }

    public string? Arguments { get; set; }

    public LaunchCommand? Launch { get; set; }

    public WindowPosition? Position { get; set; }
    public WindowSize? Size { get; set; }
}

public class ErrorCapturing
{
    public CapturingType? Type { get; set; }
    public string? OutputPath { get; set; }
    public string? FFMPEG { get; set; }
}

public enum FlaUIA
{
    UIA2,
    UIA3,
}

public enum CapturingType
{
    Screenshot,
    Recording,
}

public enum LaunchCommand
{
    Exe,
    StoreApp,
}

public record WindowPosition(int X, int Y);
public record WindowSize(int Width, int Height);
