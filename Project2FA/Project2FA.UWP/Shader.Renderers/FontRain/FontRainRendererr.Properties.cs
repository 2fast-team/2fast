using Microsoft.UI.Xaml;
using Windows.UI;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;

// This file contains the dependency properties for the MatrixRainRenderer,
// allowing users to customize the speed, density, glyph size, color, font, and glyph set of the matrix rain effect.
// https://github.com/ghost1372/DevWinUI/tree/d24ab3cfa2c1572120886868f6a1ac81bd616d35/dev/DevWinUI.Shader

namespace DevWinUI
{
    public partial class FontRainRenderer
    {
        private double matrixRainSpeed = 100.0;
        private double matrixRainDensity = 70.0;
        private double matrixRainGlyphSize = 14.0;
        private static Color GetSystemAccentColor() => new UISettings().GetColorValue(UIColorType.Accent);
        private Color matrixRainColor = GetSystemAccentColor();
        private string matrixRainFontFamily = "Consolas";
        private double matrixRainFontSize = 12.0;
        private string matrixRainGlyphs = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        public bool UseWin2DFont
        {
            get { return (bool)GetValue(UseWin2DFontProperty); }
            set { SetValue(UseWin2DFontProperty, value); }
        }

        public static readonly DependencyProperty UseWin2DFontProperty =
            DependencyProperty.Register(nameof(UseWin2DFont), typeof(bool), typeof(FontRainRenderer), new PropertyMetadata(true, OnUseWin2DFontChanged));

        private static void OnUseWin2DFontChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (FontRainRenderer)d;
            ctl.useWin2DFont = (bool)e.NewValue;
        }

        public double Speed
        {
            get { return (double)GetValue(SpeedProperty); }
            set { SetValue(SpeedProperty, value); }
        }

        public static readonly DependencyProperty SpeedProperty =
            DependencyProperty.Register(nameof(Speed), typeof(double), typeof(FontRainRenderer), new PropertyMetadata(100.0, OnSpeedChanged));

        private static void OnSpeedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (FontRainRenderer)d;
            ctl.matrixRainSpeed = (double)e.NewValue;
        }

        public double Density
        {
            get { return (double)GetValue(DensityProperty); }
            set { SetValue(DensityProperty, value); }
        }

        public static readonly DependencyProperty DensityProperty =
            DependencyProperty.Register(nameof(Density), typeof(double), typeof(FontRainRenderer), new PropertyMetadata(70.0, OnDensityChanged));

        private static void OnDensityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (FontRainRenderer)d;
            ctl.matrixRainDensity = (double)e.NewValue;
        }

        public double GlyphSize
        {
            get { return (double)GetValue(GlyphSizeProperty); }
            set { SetValue(GlyphSizeProperty, value); }
        }

        public static readonly DependencyProperty GlyphSizeProperty =
            DependencyProperty.Register(nameof(GlyphSize), typeof(double), typeof(FontRainRenderer), new PropertyMetadata(14.0, OnGlyphSizeChanged));

        private static void OnGlyphSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (FontRainRenderer)d;
            ctl.matrixRainGlyphSize = (double)e.NewValue;
        }

        public Color Color
        {
            get { return (Color)GetValue(ColorProperty); }
            set { SetValue(ColorProperty, value); }
        }

        public static readonly DependencyProperty ColorProperty =
            DependencyProperty.Register(nameof(Color), typeof(Color), typeof(FontRainRenderer), new PropertyMetadata(GetSystemAccentColor(), OnColorChanged));

        private static void OnColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (FontRainRenderer)d;
            ctl.matrixRainColor = (Color)e.NewValue;
        }

        public string FontFamily
        {
            get { return (string)GetValue(FontFamilyProperty); }
            set { SetValue(FontFamilyProperty, value); }
        }

        public static readonly DependencyProperty FontFamilyProperty =
            DependencyProperty.Register(nameof(FontFamily), typeof(string), typeof(FontRainRenderer), new PropertyMetadata("Consolas", OnFontFamilyChanged));

        private static void OnFontFamilyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (FontRainRenderer)d;
            ctl.matrixRainFontFamily = (string)e.NewValue;
        }

        public double FontSize
        {
            get { return (double)GetValue(FontSizeProperty); }
            set { SetValue(FontSizeProperty, value); }
        }

        public static readonly DependencyProperty FontSizeProperty =
            DependencyProperty.Register(nameof(FontSize), typeof(double), typeof(FontRainRenderer), new PropertyMetadata(12.0, OnFontSizeChanged));

        private static void OnFontSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (FontRainRenderer)d;
            ctl.matrixRainFontSize = (double)e.NewValue;
            ctl.InvalidateGlyphLayouts();
        }

        public string Glyphs
        {
            get { return (string)GetValue(MatrixRainGlyphsProperty); }
            set { SetValue(MatrixRainGlyphsProperty, value); }
        }

        public static readonly DependencyProperty MatrixRainGlyphsProperty =
            DependencyProperty.Register(nameof(Glyphs), typeof(string), typeof(FontRainRenderer), new PropertyMetadata("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ", OnGlyphsChanged));

        private static void OnGlyphsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (FontRainRenderer)d;
            ctl.matrixRainGlyphs = (string)e.NewValue;
            ctl.InvalidateGlyphLayouts();
        }
    }
}
