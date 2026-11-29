using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Vortice.Direct2D1;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin;
using static Vortice.Direct3D11.D3D11;
using static Vortice.Direct2D1.D2D1;

namespace YMMTextJustification;

internal sealed record PreviewFrame(BitmapSource Image, double Zoom, double Left, double Top);

internal static class LayoutPreview
{
    // The editor owns this independent WARP device. The real shape path supplies all glyph drawing.
    internal static PreviewFrame Render(TextJustificationShapeParameter settings, SegmentLayout layout, double width, PreviewFrame? viewport = null)
    {
        var parameter = new TextJustificationShapeParameter
        {
            Text = layout.Text, SegmentData = layout.Save(), Font = settings.Font,
            Mode = settings.Mode, JustifyLast = settings.JustifyLast, TextColor = settings.TextColor, KeepPunctuation = settings.KeepPunctuation
        };
        parameter.FontSize.SetFirstValue(settings.FontSize.GetFirstValue());
        parameter.MaxSpacing.SetFirstValue(settings.MaxSpacing.GetFirstValue());
        parameter.Width.SetFirstValue(width);
        D3D11CreateDevice(IntPtr.Zero, DriverType.Warp, DeviceCreationFlags.BgraSupport,
            [Vortice.Direct3D.FeatureLevel.Level_11_0], out ID3D11Device? d3d).CheckError();
        using (d3d!)
        using (var dxgi = d3d!.QueryInterface<IDXGIDevice>())
        using (var device = D2D1CreateDevice(dxgi, null))
        using (var basic = device.CreateDeviceContext())
        using (var dc = basic.QueryInterface<ID2D1DeviceContext6>())
        using (var source = parameter.CreateShapeSource(new PreviewDevices(dc)))
        {
            var timeline = new TimelineSourceDescription(new System.Drawing.Size(640, 480),
                new YukkuriMovieMaker.Player.Video.FrameTime(0, 30),
                new YukkuriMovieMaker.Player.Video.FrameTime(120, 30), 30, default, Guid.Empty, Array.Empty<ISceneInfo>());
            source.Update(new TimelineItemSourceDescription(timeline, 0, 120, 0));
            var ink = dc.GetImageLocalBounds(source.Output);
            bool empty = layout.Groups.Length == 0;
            double minX = empty ? 0 : Math.Min(0, ink.Left), minY = empty ? 0 : Math.Min(0, ink.Top);
            double maxX = empty ? 1 : Math.Max(1, ink.Right), maxY = empty ? 1 : Math.Max(1, ink.Bottom);
            if (parameter.Mode == YMMTextJustification.Layout.Mode.FixedWidth) maxX = Math.Max(maxX, width);
            double zoom = Math.Min(.75, Math.Min(1800 / (maxX - minX), 1000 / (maxY - minY)));
            if (!double.IsFinite(zoom) || zoom <= 0) throw new ArgumentException("Invalid preview dimensions.");
            double left = 70 - minX * zoom, top = 70 - minY * zoom;
            int pixelWidth = Math.Clamp((int)Math.Ceiling((maxX - minX) * zoom) + 140, 500, 2048);
            int pixelHeight = Math.Clamp((int)Math.Ceiling((maxY - minY) * zoom) + 140, 350, 1200);
            if (viewport is not null)
            {
                zoom = viewport.Zoom;
                left = viewport.Left;
                top = viewport.Top;
                pixelWidth = viewport.Image.PixelWidth;
                pixelHeight = viewport.Image.PixelHeight;
            }
            var size = new Vortice.Mathematics.SizeI(pixelWidth, pixelHeight);
            var format = new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
            using var target = dc.CreateBitmap(size, IntPtr.Zero, 0, new BitmapProperties1(format, 96, 96, BitmapOptions.Target));
            using var pixels = dc.CreateBitmap(size, IntPtr.Zero, 0,
                new BitmapProperties1(format, 96, 96, BitmapOptions.CpuRead | BitmapOptions.CannotDraw));
            using var previous = dc.Target;
            try
            {
                dc.Target = target;
                dc.Transform = Matrix3x2.CreateScale((float)zoom) * Matrix3x2.CreateTranslation((float)left, (float)top);
                dc.BeginDraw();
                dc.Clear(null);
                dc.DrawImage(source.Output);
                dc.EndDraw().CheckError();
            }
            finally { dc.Target = previous; dc.Transform = Matrix3x2.Identity; }
            pixels.CopyFromBitmap(target).CheckError();
            var mapped = pixels.Map(MapOptions.Read);
            try
            {
                int pitch = checked((int)mapped.Pitch);
                var buffer = new byte[checked(pitch * pixelHeight)];
                Marshal.Copy(mapped.Bits, buffer, 0, buffer.Length);
                var bitmap = BitmapSource.Create(pixelWidth, pixelHeight, 96, 96, PixelFormats.Pbgra32, null, buffer, pitch);
                bitmap.Freeze();
                return new(bitmap, zoom, left, top);
            }
            finally { pixels.Unmap(); }
        }
    }

    private sealed class PreviewDevices(ID2D1DeviceContext6 context) : IGraphicsDevicesAndContext
    {
        public ID2D1DeviceContext6 DeviceContext => context;
        public D3DDevices D3D => throw new NotSupportedException();
        public DXGIDevices DXGI => throw new NotSupportedException();
        public D2DDevices D2D => throw new NotSupportedException();
        public MFDevices MF => throw new NotSupportedException();
        public CacheProvider CacheProvider => throw new NotSupportedException();
        public IGraphicsDevicesAndContext CreateContext() => throw new NotSupportedException();
        public void Dispose() { }
    }
}
