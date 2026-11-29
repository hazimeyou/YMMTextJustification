using System.Runtime.InteropServices;
using SharpGen.Runtime;
using Vortice.Direct2D1;

namespace YMMTextJustification;

// A narrow COM forwarding adapter, not another renderer. The pinned SharpGen callback
// collapses a null DrawImage rectangle into a non-null zero rectangle. Preserve that
// one native fact before forwarding all parameters to the existing SDK callback.
// ABI: https://github.com/microsoft/win32metadata/blob/main/generation/WinSDK/RecompiledIdlHeaders/um/d2d1_1.h
[StructLayout(LayoutKind.Sequential)]
internal struct NativePoint { public float X; public float Y; }

[ComImport, Guid("54d7898a-a061-40a7-bec7-e465bcba2c4f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface INativeTextCommandSink
{
    [PreserveSig] int BeginDraw();
    [PreserveSig] int EndDraw();
    [PreserveSig] int SetAntialiasMode(uint mode);
    [PreserveSig] int SetTags(ulong a, ulong b);
    [PreserveSig] int SetTextAntialiasMode(uint mode);
    [PreserveSig] int SetTextRenderingParams(IntPtr value);
    [PreserveSig] int SetTransform(IntPtr value);
    [PreserveSig] int SetPrimitiveBlend(uint mode);
    [PreserveSig] int SetUnitMode(uint mode);
    [PreserveSig] int Clear(IntPtr color);
    [PreserveSig] int DrawGlyphRun(NativePoint origin, IntPtr glyphRun, IntPtr description, IntPtr brush, uint mode);
    [PreserveSig] int DrawLine(NativePoint a, NativePoint b, IntPtr brush, float width, IntPtr style);
    [PreserveSig] int DrawGeometry(IntPtr geometry, IntPtr brush, float width, IntPtr style);
    [PreserveSig] int DrawRectangle(IntPtr rectangle, IntPtr brush, float width, IntPtr style);
    [PreserveSig] int DrawBitmap(IntPtr bitmap, IntPtr destination, float opacity, uint interpolation, IntPtr source, IntPtr perspective);
    [PreserveSig] int DrawImage(IntPtr image, IntPtr offset, IntPtr rectangle, uint interpolation, uint composite);
    [PreserveSig] int DrawGdiMetafile(IntPtr image, IntPtr offset);
    [PreserveSig] int FillMesh(IntPtr mesh, IntPtr brush);
    [PreserveSig] int FillOpacityMask(IntPtr mask, IntPtr brush, IntPtr destination, IntPtr source);
    [PreserveSig] int FillGeometry(IntPtr geometry, IntPtr brush, IntPtr opacityBrush);
    [PreserveSig] int FillRectangle(IntPtr rectangle, IntPtr brush);
    [PreserveSig] int PushAxisAlignedClip(IntPtr rectangle, uint mode);
    [PreserveSig] int PushLayer(IntPtr parameters, IntPtr layer);
    [PreserveSig] int PopAxisAlignedClip();
    [PreserveSig] int PopLayer();
}

[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
internal sealed unsafe class TextCommandStream : INativeTextCommandSink
{
    private readonly TextCommandSink sink;
    private readonly IntPtr target;
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int StreamCallback(IntPtr commandList, IntPtr sink);

    internal static void Stream(ID2D1CommandList commands, TextCommandSink sink)
    {
        if (commands.NativePointer == IntPtr.Zero) throw new ObjectDisposedException(nameof(commands));
        var adapter = new TextCommandStream(sink);
        IntPtr pointer = Marshal.GetComInterfaceForObject(adapter, typeof(INativeTextCommandSink));
        try
        {
            // ID2D1CommandList inherits IUnknown + ID2D1Resource.GetFactory; Stream is slot 4.
            var stream = Marshal.GetDelegateForFunctionPointer<StreamCallback>(Method(commands.NativePointer, 4));
            new Result(stream(commands.NativePointer, pointer)).CheckError();
        }
        finally
        {
            Marshal.Release(pointer); // Only the CCW reference acquired above; borrowed resources are untouched.
            GC.KeepAlive(adapter);
            GC.KeepAlive(sink);
            GC.KeepAlive(commands);
        }
    }

    private TextCommandStream(TextCommandSink sink)
    {
        this.sink = sink;
        target = MarshallingHelpers.ToCallbackPtr<ID2D1CommandSink>(sink);
        if (target == IntPtr.Zero) throw new InvalidOperationException("Command sink callback is unavailable.");
        forwardBeginDraw = (delegate* unmanaged[Stdcall]<IntPtr, int>)Method(target, 3);
        forwardEndDraw = (delegate* unmanaged[Stdcall]<IntPtr, int>)Method(target, 4);
        forwardSetAntialiasMode = (delegate* unmanaged[Stdcall]<IntPtr, uint, int>)Method(target, 5);
        forwardSetTags = (delegate* unmanaged[Stdcall]<IntPtr, ulong, ulong, int>)Method(target, 6);
        forwardSetTextAntialiasMode = (delegate* unmanaged[Stdcall]<IntPtr, uint, int>)Method(target, 7);
        forwardSetTextRenderingParams = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)Method(target, 8);
        forwardSetTransform = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)Method(target, 9);
        forwardSetPrimitiveBlend = (delegate* unmanaged[Stdcall]<IntPtr, uint, int>)Method(target, 10);
        forwardSetUnitMode = (delegate* unmanaged[Stdcall]<IntPtr, uint, int>)Method(target, 11);
        forwardClear = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)Method(target, 12);
        forwardDrawGlyphRun = (delegate* unmanaged[Stdcall]<IntPtr, NativePoint, IntPtr, IntPtr, IntPtr, uint, int>)Method(target, 13);
        forwardDrawLine = (delegate* unmanaged[Stdcall]<IntPtr, NativePoint, NativePoint, IntPtr, float, IntPtr, int>)Method(target, 14);
        forwardDrawGeometry = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, float, IntPtr, int>)Method(target, 15);
        forwardDrawRectangle = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, float, IntPtr, int>)Method(target, 16);
        forwardDrawBitmap = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, float, uint, IntPtr, IntPtr, int>)Method(target, 17);
        forwardDrawImage = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, IntPtr, uint, uint, int>)Method(target, 18);
        forwardDrawGdiMetafile = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, int>)Method(target, 19);
        forwardFillMesh = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, int>)Method(target, 20);
        forwardFillOpacityMask = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, IntPtr, IntPtr, int>)Method(target, 21);
        forwardFillGeometry = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, IntPtr, int>)Method(target, 22);
        forwardFillRectangle = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, int>)Method(target, 23);
        forwardPushAxisAlignedClip = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, int>)Method(target, 24);
        forwardPushLayer = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, int>)Method(target, 25);
        forwardPopAxisAlignedClip = (delegate* unmanaged[Stdcall]<IntPtr, int>)Method(target, 26);
        forwardPopLayer = (delegate* unmanaged[Stdcall]<IntPtr, int>)Method(target, 27);
    }

    private static IntPtr Method(IntPtr instance, int slot) =>
        Marshal.ReadIntPtr(Marshal.ReadIntPtr(instance), slot * IntPtr.Size);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, int> forwardBeginDraw;
    public int BeginDraw() => forwardBeginDraw(target);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, int> forwardEndDraw;
    public int EndDraw() => forwardEndDraw(target);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, uint, int> forwardSetAntialiasMode;
    public int SetAntialiasMode(uint mode) => forwardSetAntialiasMode(target, mode);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, ulong, ulong, int> forwardSetTags;
    public int SetTags(ulong a, ulong b) => forwardSetTags(target, a, b);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, uint, int> forwardSetTextAntialiasMode;
    public int SetTextAntialiasMode(uint mode) => forwardSetTextAntialiasMode(target, mode);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int> forwardSetTextRenderingParams;
    public int SetTextRenderingParams(IntPtr value) => forwardSetTextRenderingParams(target, value);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int> forwardSetTransform;
    public int SetTransform(IntPtr value) => forwardSetTransform(target, value);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, uint, int> forwardSetPrimitiveBlend;
    public int SetPrimitiveBlend(uint mode) => forwardSetPrimitiveBlend(target, mode);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, uint, int> forwardSetUnitMode;
    public int SetUnitMode(uint mode) => forwardSetUnitMode(target, mode);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int> forwardClear;
    public int Clear(IntPtr color) => forwardClear(target, color);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, NativePoint, IntPtr, IntPtr, IntPtr, uint, int> forwardDrawGlyphRun;
    public int DrawGlyphRun(NativePoint origin, IntPtr glyphRun, IntPtr description, IntPtr brush, uint mode) => forwardDrawGlyphRun(target, origin, glyphRun, description, brush, mode);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, NativePoint, NativePoint, IntPtr, float, IntPtr, int> forwardDrawLine;
    public int DrawLine(NativePoint a, NativePoint b, IntPtr brush, float width, IntPtr style) => forwardDrawLine(target, a, b, brush, width, style);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, float, IntPtr, int> forwardDrawGeometry;
    public int DrawGeometry(IntPtr geometry, IntPtr brush, float width, IntPtr style) => forwardDrawGeometry(target, geometry, brush, width, style);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, float, IntPtr, int> forwardDrawRectangle;
    public int DrawRectangle(IntPtr rectangle, IntPtr brush, float width, IntPtr style) => forwardDrawRectangle(target, rectangle, brush, width, style);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, float, uint, IntPtr, IntPtr, int> forwardDrawBitmap;
    public int DrawBitmap(IntPtr bitmap, IntPtr destination, float opacity, uint interpolation, IntPtr source, IntPtr perspective) => forwardDrawBitmap(target, bitmap, destination, opacity, interpolation, source, perspective);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, IntPtr, uint, uint, int> forwardDrawImage;
    public int DrawImage(IntPtr image, IntPtr offset, IntPtr rectangle, uint interpolation, uint composite)
    {
        bool? previous = sink.NativeImageRectangleIsNull;
        sink.NativeImageRectangleIsNull = rectangle == IntPtr.Zero;
        try { return forwardDrawImage(target, image, offset, rectangle, interpolation, composite); }
        finally { sink.NativeImageRectangleIsNull = previous; }
    }

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, int> forwardDrawGdiMetafile;
    public int DrawGdiMetafile(IntPtr image, IntPtr offset) => forwardDrawGdiMetafile(target, image, offset);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, int> forwardFillMesh;
    public int FillMesh(IntPtr mesh, IntPtr brush) => forwardFillMesh(target, mesh, brush);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, IntPtr, IntPtr, int> forwardFillOpacityMask;
    public int FillOpacityMask(IntPtr mask, IntPtr brush, IntPtr destination, IntPtr source) => forwardFillOpacityMask(target, mask, brush, destination, source);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, IntPtr, int> forwardFillGeometry;
    public int FillGeometry(IntPtr geometry, IntPtr brush, IntPtr opacityBrush) => forwardFillGeometry(target, geometry, brush, opacityBrush);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, int> forwardFillRectangle;
    public int FillRectangle(IntPtr rectangle, IntPtr brush) => forwardFillRectangle(target, rectangle, brush);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, int> forwardPushAxisAlignedClip;
    public int PushAxisAlignedClip(IntPtr rectangle, uint mode) => forwardPushAxisAlignedClip(target, rectangle, mode);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, int> forwardPushLayer;
    public int PushLayer(IntPtr parameters, IntPtr layer) => forwardPushLayer(target, parameters, layer);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, int> forwardPopAxisAlignedClip;
    public int PopAxisAlignedClip() => forwardPopAxisAlignedClip(target);

    private readonly delegate* unmanaged[Stdcall]<IntPtr, int> forwardPopLayer;
    public int PopLayer() => forwardPopLayer(target);

}
