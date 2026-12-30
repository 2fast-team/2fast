using ComputeSharp.D2D1.Uwp;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;
using Microsoft.Graphics.Canvas.UI;
using Microsoft.Graphics.Canvas.UI.Xaml;
using System;
using System.Numerics;

// This class implements the Matrix Rain effect, inspired by the iconic "digital rain" from The Matrix movies.
// It uses Win2D for rendering and supports both shader-based and text-based rendering paths for crisp glyphs.
// https://github.com/ghost1372/DevWinUI/tree/d24ab3cfa2c1572120886868f6a1ac81bd616d35/dev/DevWinUI.Shader

namespace DevWinUI
{
    public partial class FontRainRenderer : RendererBase
    {
        private PixelShaderEffect<FontRainShader>? _effect;
        private float _timeAccumulator = 0f;
        private bool useWin2DFont = true;

        // Cached per-frame resources — recreated only when font/size/canvas dimensions change.
        // Avoids allocating CanvasTextFormat + CanvasTextLayout + ch.ToString() on every Draw call.
        private CanvasTextFormat? _cachedTextFormat;
        private float _cachedFormatFontSize;
        private string? _cachedFormatFontFamily;

        private CanvasTextLayout?[]? _glyphLayouts;
        private Vector2[]? _glyphOffsets;
        private float _cachedLayoutCellW;
        private float _cachedLayoutCellH;
        private string[]? _glyphStrings;

        // Stable random seeds are cached by grid dimensions and reused across animation frames.
        private float[]? _columnSeedCache;
        private float[]? _columnSeed2Cache;
        private float[]? _streamLengthSeedCache;
        private float[]? _streamLengthSeed2Cache;
        private float[]? _cellFlickerSeedCache;
        private int _cachedRenderCols = -1;
        private int _cachedRenderRows = -1;
        private CanvasRenderTarget? _glyphAtlas;
        private float _cachedAtlasCellW;
        private float _cachedAtlasCellH;
        private float _cachedAtlasDpi;

        public override void CreateResources(CanvasAnimatedControl sender, CanvasCreateResourcesEventArgs args)
        {
            Dispose();
            _effect = new PixelShaderEffect<FontRainShader>();
        }

        private static float Hash11(float p)
        {
            p = Frac(p * 0.1031f);
            p *= p + 33.33f;
            p *= p + p;
            return Frac(p);
        }

        private static float Hash21(Vector2 p)
        {
            // Port of the shader Hash21: p3 = frac((p.X, p.Y, p.X) * 0.1031);
            float3 p3 = new float3(p.X, p.Y, p.X);
            p3.X = Frac(p3.X * 0.1031f);
            p3.Y = Frac(p3.Y * 0.1031f);
            p3.Z = Frac(p3.Z * 0.1031f);

            // scalar = dot(p3, p3.YZX + 33.33f)
            float scalar = p3.X * (p3.Y + 33.33f) + p3.Y * (p3.Z + 33.33f) + p3.Z * (p3.X + 33.33f);

            // add scalar to each component (matches shader p3 += dot(...)) and frac
            p3.X = Frac(p3.X + scalar);
            p3.Y = Frac(p3.Y + scalar);
            p3.Z = Frac(p3.Z + scalar);

            return Frac((p3.X + p3.Y) * p3.Z);
        }

        private static float Frac(float v) => v - MathF.Floor(v);
        private static float Frac(double v) => (float)(v - Math.Floor(v));

        private static float Dot(float3 a, float3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        private struct float3 { public float X, Y, Z; public float3(float x, float y, float z) { X = x; Y = y; Z = z; } }

        public override void Update(ICanvasAnimatedControl sender, CanvasAnimatedUpdateEventArgs args)
        {
            if (!useWin2DFont && _effect == null) return;
        
            UpdateBreathing(currentBassEnergy, breathingIntensity);

            TimeSpan elapsedTime = args.Timing.ElapsedTime;

            _timeAccumulator += (float)elapsedTime.TotalSeconds;
        }

        private CanvasTextFormat GetOrCreateTextFormat()
        {
            var fontFamily = matrixRainFontFamily ?? "Segoe UI";
            var fontSize = (float)matrixRainFontSize;
            if (_cachedTextFormat == null
                || _cachedFormatFontFamily != fontFamily
                || _cachedFormatFontSize != fontSize)
            {
                InvalidateGlyphLayouts();
                _cachedTextFormat?.Dispose();
                _cachedTextFormat = new CanvasTextFormat
                {
                    FontFamily = fontFamily,
                    FontSize = fontSize,
                    HorizontalAlignment = CanvasHorizontalAlignment.Left,
                    VerticalAlignment = CanvasVerticalAlignment.Top,
                    Options = CanvasDrawTextOptions.EnableColorFont
                };
                _cachedFormatFontFamily = fontFamily;
                _cachedFormatFontSize = fontSize;
            }
            return _cachedTextFormat;
        }

        private void InvalidateGlyphLayouts()
        {
            // Font metrics and glyph changes invalidate both layouts and their rendered atlas.
            _glyphAtlas?.Dispose();
            _glyphAtlas = null;

            ReleaseGlyphLayouts();
        }

        private void ReleaseGlyphLayouts()
        {
            if (_glyphLayouts != null)
            {
                foreach (var l in _glyphLayouts)
                    l?.Dispose();
            }
            _glyphLayouts = null;
            _glyphOffsets = null;
            _cachedLayoutCellW = 0f;
            _cachedLayoutCellH = 0f;
        }

        private CanvasTextLayout GetOrCreateGlyphLayout(
            ICanvasResourceCreator device, int charIndex, float cellW, float cellH, CanvasTextFormat fmt)
        {
            int count = matrixRainGlyphs.Length;
            if (_glyphLayouts == null
                || _glyphLayouts.Length != count
                || _cachedLayoutCellW != cellW
                || _cachedLayoutCellH != cellH)
            {
                InvalidateGlyphLayouts();
                _glyphLayouts = new CanvasTextLayout[count];
                _glyphOffsets = new Vector2[count];
                _cachedLayoutCellW = cellW;
                _cachedLayoutCellH = cellH;

                // Pre-build single-char strings once to avoid ToString() allocations per glyph per frame.
                _glyphStrings = new string[count];
                for (int i = 0; i < count; i++)
                    _glyphStrings[i] = matrixRainGlyphs[i].ToString();
            }

            if (_glyphLayouts[charIndex] == null)
            {
                _glyphLayouts[charIndex] = new CanvasTextLayout(device, _glyphStrings![charIndex], fmt, cellW, cellH);
                var bounds = _glyphLayouts[charIndex]!.LayoutBounds;
                _glyphOffsets![charIndex] = new Vector2(
                    MathF.Max(0, (cellW - (float)bounds.Width) / 2f),
                    MathF.Max(0, (cellH - (float)bounds.Height) / 2f));
            }

            return _glyphLayouts[charIndex]!;
        }

        private CanvasRenderTarget GetOrCreateGlyphAtlas(
            ICanvasResourceCreatorWithDpi device, float cellW, float cellH, CanvasTextFormat fmt)
        {
            if (_glyphAtlas != null
                && _cachedAtlasCellW == cellW
                && _cachedAtlasCellH == cellH
                && _cachedAtlasDpi == device.Dpi)
                return _glyphAtlas;

            _glyphAtlas?.Dispose();
            _glyphAtlas = null;

            var atlas = new CanvasRenderTarget(device, cellW * matrixRainGlyphs.Length, cellH);
            var created = false;
            try
            {
                // Store white glyph masks so each frame can apply its own color and alpha in one sprite batch.
                using (var atlasSession = atlas.CreateDrawingSession())
                {
                    atlasSession.Clear(Windows.UI.Colors.Transparent);
                    for (int i = 0; i < matrixRainGlyphs.Length; i++)
                    {
                        var layout = GetOrCreateGlyphLayout(device, i, cellW, cellH, fmt);
                        var offset = _glyphOffsets![i];
                        atlasSession.DrawTextLayout(layout, i * cellW + offset.X, offset.Y, Windows.UI.Colors.White);
                    }
                }

                // Text layouts are only needed while baking the atlas, so release them once it is ready.
                ReleaseGlyphLayouts();
                _cachedAtlasCellW = cellW;
                _cachedAtlasCellH = cellH;
                _cachedAtlasDpi = device.Dpi;
                _glyphAtlas = atlas;
                created = true;
                return atlas;
            }
            finally
            {
                if (!created)
                    atlas.Dispose();
            }
        }

        private static bool SupportsGlyphAtlas(string glyphs)
        {
            // Keep color-font and non-ASCII glyphs on the original text path to preserve their rendering.
            if (glyphs.Length < 36)
                return false;

            foreach (char glyph in glyphs)
            {
                if (glyph > 0x7F)
                    return false;
            }

            return true;
        }

        private void EnsureRenderCaches(int cols, int rows)
        {
            if (_cachedRenderCols == cols && _cachedRenderRows == rows)
                return;

            _columnSeedCache = new float[cols];
            _columnSeed2Cache = new float[cols];
            _streamLengthSeedCache = new float[cols];
            _streamLengthSeed2Cache = new float[cols];
            _cellFlickerSeedCache = new float[cols * rows];
            _cachedRenderCols = cols;
            _cachedRenderRows = rows;

            for (int x = 0; x < cols; x++)
            {
                _columnSeedCache[x] = Hash11(x * 73.1f + 19.7f);
                _columnSeed2Cache[x] = Hash11(x * 131.7f + 5.3f);
                _streamLengthSeedCache[x] = Hash11(x * 47.3f);
                _streamLengthSeed2Cache[x] = Hash11(x * 23.9f);

                for (int y = 0; y < rows; y++)
                    _cellFlickerSeedCache[y * cols + x] = Hash11(x + y * 57.0f);
            }
        }

        public override void Draw(ICanvasAnimatedControl sender, CanvasAnimatedDrawEventArgs args)
        {
            if (!isEnabled) return;

            var ds = args.DrawingSession;
            var currentSpeed = (float)matrixRainSpeed / 100f;
            var currentDensity = (float)matrixRainDensity / 100f;
            if (useWin2DFont)
            {
                // Draw matrix rain using Win2D text rendering for crisp glyphs
                float width = (float)sender.Size.Width; // DIPs
                float height = (float)sender.Size.Height; // DIPs

                float cellW = MathF.Max((float)matrixRainFontSize, 4f);
                float cellH = cellW * 2f;

                int cols = (int)MathF.Ceiling(width / cellW);
                int rows = (int)MathF.Ceiling(height / cellH);

                EnsureRenderCaches(cols, rows);
                var columnSeeds = _columnSeedCache!;
                var columnSeeds2 = _columnSeed2Cache!;
                var streamLengthSeeds = _streamLengthSeedCache!;
                var streamLengthSeeds2 = _streamLengthSeed2Cache!;
                var cellFlickerSeeds = _cellFlickerSeedCache!;

                var textFormat = GetOrCreateTextFormat();

                // Precompute center for breathing transform
                var center = new Vector2(width / 2f, height / 2f);
                ApplyBreathingTransform(ds, center, isBreathingEffectEnabled);
                var baseColor = new float3(matrixRainColor.R / 255f, matrixRainColor.G / 255f, matrixRainColor.B / 255f);

                float dpiScale = sender.Dpi / 96f;
                float cellPixelW = cellW * dpiScale;
                float cellPixelH = cellH * dpiScale;
                // Fractional pixel cells need direct text rendering to retain their original subpixel placement.
                bool canUseGlyphAtlas = SupportsGlyphAtlas(matrixRainGlyphs)
                    && MathF.Abs(cellPixelW - MathF.Round(cellPixelW)) < 0.001f
                    && MathF.Abs(cellPixelH - MathF.Round(cellPixelH)) < 0.001f;
                CanvasRenderTarget? glyphAtlas = null;
                if (canUseGlyphAtlas)
                {
                    try
                    {
                        glyphAtlas = GetOrCreateGlyphAtlas(sender, cellW, cellH, textFormat);
                    }
                    catch (ObjectDisposedException)
                    {
                        return;
                    }
                }

                CanvasSpriteBatch? spriteBatch = glyphAtlas == null
                    ? null
                    : ds.CreateSpriteBatch(CanvasSpriteSortMode.None, CanvasImageInterpolation.NearestNeighbor);

                try
                {
                    // The batch preserves glyph order while applying each cell's tint and opacity.
                    for (int x = 0; x < cols; x++)
                    {
                        float colSeed = columnSeeds[x];
                        float streamSpeed = (0.5f + colSeed * 0.8f) * currentSpeed;
                        float totalRows = rows;
                        float headY = Frac(colSeed + _timeAccumulator * streamSpeed * 0.15f) * (totalRows + 20.0f) - 10.0f;
                        int headRowPrimary = (int)MathF.Floor(headY);

                        float colSeed2 = columnSeeds2[x];
                        float streamSpeed2 = (0.3f + colSeed2 * 0.5f) * currentSpeed;
                        float headY2 = Frac(colSeed2 * 0.5f + _timeAccumulator * streamSpeed2 * 0.15f) * (totalRows + 20.0f) - 10.0f;
                        float streamLen = 6.0f + streamLengthSeeds[x] * 18.0f * currentDensity;
                        float streamLen2 = 4.0f + streamLengthSeeds2[x] * 12.0f * currentDensity;
                        int firstRow = Math.Max(0, (int)MathF.Floor(MathF.Min(headY - streamLen, headY2 - streamLen2)) + 1);
                        int lastRow = Math.Min(rows - 1, (int)MathF.Floor(MathF.Max(headY, headY2)));

                        for (int y = firstRow; y <= lastRow; y++)
                        {
                            float dist = headY - y;
                            bool isHead = (y == headRowPrimary);
                            float dist2 = headY2 - y;
                            if ((dist < 0.0f || dist >= streamLen) && (dist2 < 0.0f || dist2 >= streamLen2)) continue;

                            float brightness = 0.0f;
                            if (dist >= 0.0f && dist < streamLen)
                            {
                                brightness = MathF.Pow(MathF.Abs(1.0f - dist / streamLen), 2.5f);
                                if (dist < 1.0f) brightness = 1.0f;
                            }

                            if (dist2 >= 0.0f && dist2 < streamLen2)
                            {
                                float b2 = MathF.Pow(MathF.Abs(1.0f - dist2 / streamLen2), 2.5f) * 0.4f;
                                if (dist2 < 1.0f) b2 = 0.4f;
                                brightness = MathF.Max(brightness, b2);
                            }

                            if (brightness <= 0.001f) continue;

                            int flicker = (int)MathF.Floor(_timeAccumulator * 8.0f * cellFlickerSeeds[y * cols + x]);
                            // Use a simple hashed mix for Win2D path to ensure varied glyphs
                            float glyphSeedVal = Hash11(x * 157.0f + y * 313.0f + flicker * 7.0f);
                            glyphSeedVal = Frac(glyphSeedVal);
                            int charIndex = (int)MathF.Floor(glyphSeedVal * 36.0f);
                            float px = x * cellW;
                            float py = y * cellH;

                            // Color and alpha
                            // Head (dist < 1.0) should be white-ish; other glyphs keep the chosen color tinted by brightness.
                            float3 finalRgb;
                            byte finalA;

                            // Only treat as head when it's the primary stream head row. This ensures exactly one
                            // white-ish glyph per column (primary head), while brightness still includes the second stream.
                            if (isHead)
                            {
                                // mix toward white like the shader: lerp(color, white, 0.85)
                                const float whiteMix = 0.85f;
                                finalRgb = new float3(
                                    baseColor.X * (1 - whiteMix) + 1.0f * whiteMix,
                                    baseColor.Y * (1 - whiteMix) + 1.0f * whiteMix,
                                    baseColor.Z * (1 - whiteMix) + 1.0f * whiteMix);
                                finalA = 255;
                            }
                            else
                            {
                                // non-head: use chosen color scaled by brightness (may be influenced by either stream)
                                finalRgb = new float3(baseColor.X * brightness, baseColor.Y * brightness, baseColor.Z * brightness);
                                float a = (matrixRainColor.A / 255f) * brightness;
                                finalA = (byte)Math.Max(0f, Math.Min(255f, a * 255f));
                            }

                            var col = Windows.UI.Color.FromArgb(finalA, (byte)Math.Max(0f, Math.Min(255f, finalRgb.X * 255f)), (byte)Math.Max(0f, Math.Min(255f, finalRgb.Y * 255f)), (byte)Math.Max(0f, Math.Min(255f, finalRgb.Z * 255f)));

                            if (spriteBatch != null)
                            {
                                var tint = new Vector4(col.R / 255f, col.G / 255f, col.B / 255f, col.A / 255f);
                                var sourceRect = new Windows.Foundation.Rect(charIndex * cellW, 0, cellW, cellH);
                                var destRect = new Windows.Foundation.Rect(px, py, cellW, cellH);
                                spriteBatch.DrawFromSpriteSheet(glyphAtlas!, destRect, sourceRect, tint);
                            }
                            else
                            {
                                // Unsupported glyph sets keep the original Win2D text-rendering behavior.
                                try
                                {
                                    var layout = GetOrCreateGlyphLayout(sender, charIndex, cellW, cellH, textFormat);
                                    var offset = _glyphOffsets![charIndex];

                                    // Draw the glyph with computed color
                                    ds.DrawTextLayout(layout, px + offset.X, py + offset.Y, col);
                                }
                                catch (ObjectDisposedException)
                                {
                                    return;
                                }
                            }
                        }
                    }
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                finally
                {
                    spriteBatch?.Dispose();
                }

                ResetTransform(ds, isBreathingEffectEnabled);
                return;
            }

            // Fallback: original shader-based rendering
            if (_effect == null) return;

            float widthPx = sender.ConvertDipsToPixels((float)sender.Size.Width, CanvasDpiRounding.Round);
            float heightPx = sender.ConvertDipsToPixels((float)sender.Size.Height, CanvasDpiRounding.Round);

            var center2 = new Vector2((float)sender.Size.Width / 2, (float)sender.Size.Height / 2);

            _effect.ConstantBuffer = new FontRainShader(
                _timeAccumulator,
                new float2(widthPx, heightPx),
                currentSpeed,
                currentDensity,
                (float)matrixRainGlyphSize,
                new float4(matrixRainColor.R / 255f, matrixRainColor.G / 255f, matrixRainColor.B / 255f, matrixRainColor.A / 255f)
            );

            ApplyBreathingTransform(ds, center2, isBreathingEffectEnabled);
            ds.DrawImage(_effect);
            ResetTransform(ds, isBreathingEffectEnabled);
        }

        public override void Dispose()
        {
            InvalidateGlyphLayouts();
            _cachedTextFormat?.Dispose();
            _cachedTextFormat = null;
            _glyphStrings = null;
            _columnSeedCache = null;
            _columnSeed2Cache = null;
            _streamLengthSeedCache = null;
            _streamLengthSeed2Cache = null;
            _cellFlickerSeedCache = null;
            _cachedRenderCols = -1;
            _cachedRenderRows = -1;
            _effect?.Dispose();
            _effect = null;
        }
    }
}
