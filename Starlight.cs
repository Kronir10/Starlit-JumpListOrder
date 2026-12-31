// Starlit Jump List Order - the night sky look of Nebula, Glass and Void: the horizon under the title,
// the faint stars above it, and the constellation line that joins the pinned items.
// The same look as Starlit Observatory. Everything here is still: it is drawn once, and again only
// when the theme or the window's size changes. Light and Dark stay plain.

using System;
using System.Windows;
using System.Windows.Media;

namespace StarlitJump
{
    // The brushes of the look, made once for each theme.
    public sealed class Starlight
    {
        public bool On;
        public bool Stars;              // the faint ones above the horizon
        public Brush Curve;             // the horizon
        public Brush Halo;              // the soft edge around it
        public Color? Tint;             // the light below it
        public Brush Line;              // joins the pinned items
        public Brush Knot;              // an item that is not selected
        public Brush Glow;              // around the star of the selected one

        public static readonly Color[] Dust = new Color[] { Themes.ParseColor("#C2CCFF"), Themes.ParseColor("#C9A8FF") };

        public static Starlight Plain() { return new Starlight(); }

        public static Starlight Night(string blue, string light, string purple, string tint, string line, string knot, bool stars)
        {
            Color b = Themes.ParseColor(blue), p = Themes.ParseColor(purple);
            GradientStopCollection curve = new GradientStopCollection();
            curve.Add(new GradientStop(Fade(b, 0), 0));
            curve.Add(new GradientStop(b, 0.3));
            curve.Add(new GradientStop(Themes.ParseColor(light), 0.55));
            curve.Add(new GradientStop(p, 0.75));
            curve.Add(new GradientStop(Fade(p, 0), 1));

            GradientStopCollection glow = new GradientStopCollection();
            glow.Add(new GradientStop(Fade(p, 0.75), 0));
            glow.Add(new GradientStop(Fade(p, 0.35), 0.4));
            glow.Add(new GradientStop(Fade(p, 0), 1));
            RadialGradientBrush round = new RadialGradientBrush(glow);
            round.Freeze();

            Starlight look = new Starlight();
            look.On = true;
            look.Stars = stars;
            look.Curve = Across(curve, 1);
            look.Halo = Across(curve, 0.25);
            if (tint != null) look.Tint = Themes.ParseColor(tint);
            look.Line = Themes.MakeBrush(line);
            look.Knot = Themes.MakeBrush(knot);
            look.Glow = round;
            return look;
        }

        public static Color Fade(Color color, double share)
        {
            color.A = (byte)Math.Round(color.A * share);
            return color;
        }

        private static Brush Across(GradientStopCollection stops, double opacity)
        {
            LinearGradientBrush brush = new LinearGradientBrush(stops.Clone(), new Point(0, 0), new Point(1, 0));
            brush.Opacity = opacity;
            brush.Freeze();
            return brush;
        }
    }

    // Something drawn in the look of the current theme, and drawn again when the theme changes.
    public abstract class SkyPart : FrameworkElement
    {
        public static readonly DependencyProperty LookProperty = DependencyProperty.Register("Look", typeof(Starlight), typeof(SkyPart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        protected Starlight Look { get { return (Starlight)GetValue(LookProperty); } }

        protected SkyPart()
        {
            IsHitTestVisible = false;
            SetResourceReference(LookProperty, "Look");
        }
    }

    // A glowing curve like the edge of a planet, highest in the middle: the lower edge of the header.
    public sealed class Horizon : SkyPart
    {
        private const double Rise = 22;
        private const double Depth = 78;        // how far the light below it reaches

        // the height of the curve at a share of the width
        public static double At(double share, double foot) { return foot - 4 * Rise * share * (1 - share); }

        protected override void OnRender(DrawingContext d)
        {
            double w = ActualWidth, foot = ActualHeight;
            if (Look == null || !Look.On || w < 10) return;
            Point from = new Point(0, foot), bend = new Point(w / 2, foot - 2 * Rise), to = new Point(w, foot);

            Brush header = TryFindResource("Header") as Brush;
            if (header != null) d.DrawGeometry(header, null, Between(from, bend, to, 0));
            if (Look.Tint != null)
            {
                double top = foot - Rise, end = top + Depth;
                LinearGradientBrush light = new LinearGradientBrush(Starlight.Fade(Look.Tint.Value, 0.34), Starlight.Fade(Look.Tint.Value, 0), new Point(0, top), new Point(0, end));
                light.MappingMode = BrushMappingMode.Absolute;
                light.Freeze();
                d.DrawGeometry(light, null, Between(from, bend, to, end));
            }

            StreamGeometry curve = new StreamGeometry();
            using (StreamGeometryContext c = curve.Open())
            {
                c.BeginFigure(from, false, false);
                c.QuadraticBezierTo(bend, to, true, false);
            }
            curve.Freeze();
            d.DrawGeometry(null, new Pen(Look.Halo, 5), curve);
            d.DrawGeometry(null, new Pen(Look.Curve, 1.6), curve);
        }

        // the space between the curve and a straight line at y
        private static Geometry Between(Point from, Point bend, Point to, double y)
        {
            StreamGeometry shape = new StreamGeometry();
            using (StreamGeometryContext c = shape.Open())
            {
                c.BeginFigure(from, true, true);
                c.QuadraticBezierTo(bend, to, false, false);
                c.LineTo(new Point(to.X, y), false, false);
                c.LineTo(new Point(from.X, y), false, false);
            }
            shape.Freeze();
            return shape;
        }
    }

    // The faint stars above the horizon. Each has its own place, so they stay put when the window gets wider.
    public sealed class FaintStars : SkyPart
    {
        private const double Tile = 1080;
        private const int Each = 34;

        protected override void OnRender(DrawingContext d)
        {
            double w = ActualWidth, h = ActualHeight;
            if (Look == null || !Look.Stars || w < 10 || h < 10) return;
            for (int t = 0; t * Tile < w; t++)
            {
                Random random = new Random(41 + t);
                for (int i = 0; i < Each; i++)
                {
                    double x = (t + (i + random.NextDouble()) / Each) * Tile, y = random.NextDouble() * h;
                    double size = 0.4 + 0.7 * random.NextDouble(), seen = 0.18 + 0.4 * random.NextDouble();
                    Color color = Starlight.Dust[random.Next(2)];
                    if (x > w - 2 || y > Horizon.At(x / w, h) - 4) continue;
                    SolidColorBrush brush = new SolidColorBrush(Starlight.Fade(color, seen));
                    brush.Freeze();
                    d.DrawEllipse(brush, null, new Point(x, y), size, size);
                }
            }
        }
    }
}
