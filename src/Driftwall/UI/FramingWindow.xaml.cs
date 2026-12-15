using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using Driftwall.Core;
using Driftwall.Wallpaper;

namespace Driftwall.UI;

public partial class FramingWindow : Window
{
    private readonly PhotoItem _photo;
    private readonly DesktopLayout _layout;
    private readonly CancellationTokenSource _cancel = new();
    private Framing _pose = Framing.Center, _auto = Framing.Center, _start = Framing.Center;
    private Point _anchor;
    private bool _automatic, _sync;
    private int _width, _height;

    internal FramingWindow(PhotoItem photo, DesktopLayout layout)
    {
        InitializeComponent();
        _photo = photo;
        _layout = layout;
        DataContext = photo;
        Heading.Text = photo.Title;
        Hint.Text = "Loading the full photo…";
        Save.IsEnabled = Zoom.IsEnabled = false;
        Viewport.Width = layout.Width;
        Viewport.Height = layout.Height;
        var mask = new GeometryGroup { FillRule = FillRule.EvenOdd };
        mask.Children.Add(new RectangleGeometry(new Rect(0, 0, layout.Width, layout.Height)));
        var outlines = new GeometryGroup();
        foreach (var panel in layout.Panels)
        {
            var rect = new RectangleGeometry(panel);
            mask.Children.Add(rect);
            outlines.Children.Add(rect);
        }
        Gaps.Data = mask;
        Edges.Data = outlines;
        Edges.StrokeThickness = Math.Max(layout.Width, layout.Height) / 500d;
        Loaded += LoadPhoto;
        Closed += (_, _) => _cancel.Cancel();
    }

    private async void LoadPhoto(object sender, RoutedEventArgs e)
    {
        try
        {
            var token = _cancel.Token;
            var path = await AppServices.Current.Cache.GetFullAsync(_photo, token);
            token.ThrowIfCancellationRequested();
            if (path is null) { Hint.Text = "Could not download the photo. Close and try again."; return; }
            var preview = await ImageComposer.PreviewAsync(path, _layout, token);
            token.ThrowIfCancellationRequested();
            _width = preview.Width;
            _height = preview.Height;
            if (_width < _layout.Width || _height < _layout.Height)
            {
                Hint.Text = "This image is too small for the selected screens.";
                return;
            }
            Photo.Source = preview.Image;
            _auto = preview.Auto;
            Zoom.Maximum = _layout.MaxZoom(_width, _height);
            Zoom.IsEnabled = Zoom.Maximum > 1;
            Save.IsEnabled = true;
            var saved = _layout.Load(_photo.Key);
            SetPose(saved ?? _auto, saved is null);
            Hint.Text = $"{_layout.Width} × {_layout.Height}   ·   Drag the photo inside the screens. Zoom stops at native resolution. Save, then use Set to apply.";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Hint.Text = "Preview unavailable. " + ex.Message; }
    }

    private void SetPose(Framing pose, bool automatic)
    {
        if (Photo.Source is null) return;
        _automatic = automatic;
        _pose = pose with { Zoom = Math.Clamp(pose.Zoom, 1, Zoom.Maximum) };
        _sync = true;
        Zoom.Value = _pose.Zoom;
        _sync = false;
        Percent.Text = _pose.Zoom.ToString("P0");
        var crop = _layout.Crop(_width, _height, _pose);
        double scale = _layout.Width / crop.Width;
        Photo.Width = _width * scale;
        Photo.Height = _height * scale;
        Canvas.SetLeft(Photo, -crop.X * scale);
        Canvas.SetTop(Photo, -crop.Y * scale);
    }

    private void BeginDrag(object sender, MouseButtonEventArgs e)
    {
        if (Photo.Source is null) return;
        _anchor = e.GetPosition(Viewport);
        _start = _pose;
        Viewport.CaptureMouse();
    }

    private void Drag(object sender, MouseEventArgs e)
    {
        if (!Viewport.IsMouseCaptured) return;
        var delta = e.GetPosition(Viewport) - _anchor;
        SetPose(_start.Pan(delta, Photo.Width - _layout.Width, Photo.Height - _layout.Height), false);
    }

    private void EndDrag(object sender, MouseButtonEventArgs e) => Viewport.ReleaseMouseCapture();
    private void Automatic(object sender, RoutedEventArgs e) => SetPose(_auto, true);
    private void Center(object sender, RoutedEventArgs e) => SetPose(Framing.Center, false);
    private void ZoomChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_sync && Photo?.Source is not null) SetPose(_pose with { Zoom = e.NewValue }, false);
    }

    private void SaveCrop(object sender, RoutedEventArgs e)
    {
        try
        {
            _layout.Save(_photo.Key, _automatic ? null : _pose);
            DialogResult = true;
        }
        catch (Exception ex) { Hint.Text = "Could not save the crop. " + ex.Message; }
    }
}
