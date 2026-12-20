using System;
using System.IO;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace EPet;

/// <summary>
/// Plays an animated GIF inside a WPF Image without any external dependency.
/// WPF's GifBitmapDecoder already exposes every frame; we just switch them on a timer.
/// </summary>
public sealed class GifAnimator : IDisposable
{
    private readonly Image _target;
    private readonly BitmapSource[] _frames;
    private readonly int[] _delaysMs;
    private readonly DispatcherTimer _timer;
    private int _index;

    public BitmapSource FirstFrame => _frames.Length > 0 ? _frames[0] : null;

    public GifAnimator(string path, Image target)
    {
        _target = target;

        using var stream = File.OpenRead(path);
        var decoder = new GifBitmapDecoder(
            stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);

        var count = Math.Max(1, decoder.Frames.Count);
        _frames = new BitmapSource[count];
        _delaysMs = new int[count];

        for (var i = 0; i < count; i++)
        {
            var frame = decoder.Frames[i];
            frame.Freeze();
            _frames[i] = frame;
            _delaysMs[i] = ReadDelay(frame);
        }

        _timer = new DispatcherTimer();
        _timer.Tick += OnTick;
    }

    private static int ReadDelay(BitmapSource frame)
    {
        try
        {
            if (frame.Metadata is BitmapMetadata metadata)
            {
                var value = metadata.GetQuery("/grctlext/Delay");
                if (value is ushort hundredths && hundredths > 0)
                    return Math.Max(20, hundredths * 10);
            }
        }
        catch
        {
            // Some GIFs have unusual metadata; the default delay below is fine.
        }
        return 100;
    }

    public void Start()
    {
        if (_frames.Length <= 1)
        {
            _target.Source = _frames[0];
            return;
        }

        _index = 0;
        _target.Source = _frames[0];
        _timer.Interval = TimeSpan.FromMilliseconds(_delaysMs[0]);
        _timer.Start();
    }

    private void OnTick(object sender, EventArgs e)
    {
        _index = (_index + 1) % _frames.Length;
        _target.Source = _frames[_index];
        _timer.Interval = TimeSpan.FromMilliseconds(_delaysMs[_index]);
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= OnTick;
    }
}
