using SharpGen.Runtime;
using Vortice.DirectWrite;

namespace YMMTextJustification;

// Per processor, two recent local faces (e.g. Latin + Japanese fallback).
// DirectWrite owns the definition of face equality. Each stored reference is independently
// acquired, never a borrowed callback wrapper or a pointer left over from a previous stream.
internal sealed class GlyphCharacterMapCache : IDisposable
{
    private sealed record Entry(IDWriteFontFaceReference Identity, bool Symbols, string? Marker, GlyphCharacterMap Map)
    {
        internal bool Matches(IDWriteFontFaceReference identity, bool symbols, string? marker) =>
            Symbols == symbols && Marker == marker && Identity.Equals(identity);
    }

    private Entry? first, second;
    private readonly Lock gate = new();
    private bool disposed;

    internal GlyphCharacterMap Get(IDWriteFontFace face, bool symbols, string? marker)
    {
        // A multi-code-unit marker never extends the map. Don't retain unbounded user strings.
        if (marker?.Length != 1) marker = null;
        IDWriteFontFaceReference? identity;
        try
        {
            using var current = face.QueryInterfaceOrNull<IDWriteFontFace3>();
            identity = current?.FontFaceReference;
        }
        catch (SharpGenException)
        {
            // Some providers cannot produce a stable reference. Use the original per-stream path.
            identity = null;
        }
        if (identity is null) return new(face, symbols, marker);
        try
        {
            if (identity.Locality != Locality.Local) return new(face, symbols, marker);
            lock (gate)
            {
                ObjectDisposedException.ThrowIf(disposed, this);
                if (first?.Matches(identity, symbols, marker) == true) return first.Map;
                if (second?.Matches(identity, symbols, marker) == true)
                {
                    (first, second) = (second, first);
                    return first.Map;
                }
                var map = new GlyphCharacterMap(face, symbols, marker);
                var next = new Entry(identity, symbols, marker, map);
                var evicted = second;
                second = first;
                first = next;
                identity = null; // transferred to the cache
                evicted?.Identity.Dispose();
                return map;
            }
        }
        finally { identity?.Dispose(); }
    }

    internal void Clear()
    {
        lock (gate)
        {
            var a = first;
            var b = second;
            first = second = null;
            try { a?.Identity.Dispose(); }
            finally { b?.Identity.Dispose(); }
        }
    }

    public void Dispose()
    {
        lock (gate) disposed = true;
        Clear();
    }
}
