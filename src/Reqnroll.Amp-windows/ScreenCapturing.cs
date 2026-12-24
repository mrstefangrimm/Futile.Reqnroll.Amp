using FlaUI.Core.Capturing;
using Microsoft.Extensions.Options;

namespace Reqnroll.Amp;

public interface IScreenCapturing : IDisposable
{
    void TakeScreenshot(FeatureContext featureContext, ScenarioContext scenarioContext);

    bool IsRecording { get; }
    void StartRecording();
    void StopRecording(FeatureContext featureContext, ScenarioContext scenarioContext);
}

public class ScreenCapturing : IScreenCapturing
{
    private readonly bool _takeScreenShots;
    private readonly bool _takeRecording;
    private readonly string? _outputPath;
    private readonly string? _ffmpegExecutable;

    private bool _disposed;
    private bool _recording;
    private string? _ffmpegTempFile;
    private VideoRecorder? _videoRecorder;

    public ScreenCapturing(IOptions<AmpSettings> configuration)
    {
        var capturing = configuration.Value.FlaUi?.Settings?.Capturing;
        if (capturing == null)
        {
            return;
        }

        _takeScreenShots = capturing.Type == CapturingType.Screenshot;
        _takeRecording = capturing.Type == CapturingType.Recording;

        if (!_takeScreenShots && !_takeRecording)
        {
            return;
        }

        _outputPath = !string.IsNullOrWhiteSpace(capturing.OutputPath)
            ? capturing.OutputPath
            : throw new InvalidOperationException("Invalid or missing FlaUI screen capturing output path.");

        if (_takeRecording)
        {
            _ffmpegExecutable = !string.IsNullOrWhiteSpace(capturing.FFMPEG)
                ? capturing.FFMPEG
                : throw new InvalidOperationException("Invalid or missing FlaUI screen capturing FFMPEG path.");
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
        try
        {
            _videoRecorder?.Dispose();
            _videoRecorder = null;
            _recording = false;
        }
        finally
        {
            TryDeleteTempFile();
        }
    }

    public void TakeScreenshot(FeatureContext featureContext, ScenarioContext scenarioContext)
    {
        if (_takeScreenShots && scenarioContext.ScenarioExecutionStatus == ScenarioExecutionStatus.TestError)
        {
            var img = Capture.Screen();
            img.ApplyOverlays(new MouseOverlay(img));

            Directory.CreateDirectory(_outputPath!);
            string filename = BuildArtifactFilename(featureContext, scenarioContext, "png");
            img.ToFile(Path.Combine(_outputPath!, filename));
        }
    }

    public bool IsRecording => _recording;

    public void StartRecording()
    {
        if (_takeRecording)
        {
            _videoRecorder?.Dispose();
            TryDeleteTempFile();

            _ffmpegTempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.avi");
            _recording = true;

            _videoRecorder = new VideoRecorder(
                new VideoRecorderSettings
                {
                    VideoFormat = VideoFormat.xvid,
                    VideoQuality = 5,
                    ffmpegPath = _ffmpegExecutable,
                    TargetVideoPath = _ffmpegTempFile
                },
                r =>
                {
                    var img = Capture.Screen();
                    img.ApplyOverlays(new InfoOverlay(img) { RecordTimeSpan = r.RecordTimeSpan, OverlayStringFormat = @"{rt:hh\:mm\:ss\.fff} / {name} / CPU: {cpu} / RAM: {mem.p.used}/{mem.p.tot} ({mem.p.used.perc})" }, new MouseOverlay(img));
                    return img;
                });
        }
    }

    public void StopRecording(FeatureContext featureContext, ScenarioContext scenarioContext)
    {
        if (!_recording)
        {
            return;
        }

        try
        {
            _videoRecorder?.Stop();
        }
        finally
        {
            _videoRecorder?.Dispose();
            _videoRecorder = null;
            _recording = false;
        }

        if (string.IsNullOrEmpty(_ffmpegTempFile) || !File.Exists(_ffmpegTempFile))
        {
            return;
        }

        try
        {
            if (scenarioContext.ScenarioExecutionStatus == ScenarioExecutionStatus.TestError)
            {
                Directory.CreateDirectory(_outputPath!);
                string filename = BuildArtifactFilename(featureContext, scenarioContext, "avi");
                File.Move(_ffmpegTempFile, Path.Combine(_outputPath!, filename), overwrite: true);
            }
        }
        finally
        {
            TryDeleteTempFile();
        }
    }

    private void TryDeleteTempFile()
    {
        var tempFile = _ffmpegTempFile;
        _ffmpegTempFile = null;

        if (!string.IsNullOrEmpty(tempFile) && File.Exists(tempFile))
        {
            File.Delete(tempFile);
        }
    }

    private static string BuildArtifactFilename(FeatureContext featureContext, ScenarioContext scenarioContext, string extension)
    {
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HHmmss");
        var featureTitle = SanitizeFileName(featureContext.FeatureInfo.Title);
        var scenarioTitle = SanitizeFileName(scenarioContext.ScenarioInfo.Title);
        return $"{timestamp} {featureTitle} {scenarioTitle} {scenarioContext.ScenarioExecutionStatus}.{extension}";
    }

    private static string SanitizeFileName(string value)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        return string.Concat(value.Select(ch => invalidChars.Contains(ch) ? '_' : ch));
    }
}
