using System;
using System.Windows;
using System.Windows.Media;

namespace Wallseum
{
    /// Dönem çerçevesi. Çizgiler Mac sürümüyle aynı ölçülerdedir.
    sealed class MuseumBorder : FrameworkElement
    {
        readonly Palette palette;
        readonly double weight;
        readonly int motifs;

        /// motifs: süslenen köşe sayısı. Pencerede yalnız üst köşeler; alttakiler düğmenin üstüne biner.
        public MuseumBorder(Palette palette, double weight, int motifs = 4)
        {
            this.motifs = motifs;
            this.palette = palette;
            this.weight = weight;
            IsHitTestVisible = false;
        }

        protected override void OnRender(DrawingContext g)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w <= 20 || h <= 20) return;
            var square = palette.Style == "artDeco" || palette.Style == "chinese";
            var bounds = new Rect(weight, weight, w - 2 * weight, h - 2 * weight);
            var count = weight >= 2 ? 3 : 2;
            for (var i = 0; i < count; i++)
            {
                var margin = i * Math.Max(2, weight);
                if (bounds.Width <= 2 * margin || bounds.Height <= 2 * margin) break;
                var box = Rect.Inflate(bounds, -margin, -margin);
                var radius = square ? 0 : 6;
                g.DrawRoundedRectangle(null, i == 1 ? Palette.Line(palette.Base, 1, 0.85) : Palette.Line(palette.Gold, i == 0 ? weight : 1), box, radius, radius);
            }
            if (weight < 2) return;
            var pen = Palette.Line(palette.Gold, 1);
            var shape = new StreamGeometry();
            using (var path = shape.Open())
            {
                for (var index = 0; index < motifs; index++)
                {
                    double dx = index % 2 == 0 ? 1 : -1, dy = index < 2 ? 1 : -1;
                    double x = index % 2 == 0 ? bounds.Left : bounds.Right, y = index < 2 ? bounds.Top : bounds.Bottom;
                    if (palette.LightRail || palette.Style == "artDeco" || palette.Style == "japanese")
                    {
                        for (var i = 1; i <= 3; i++)
                        {
                            var step = i * 5;
                            path.BeginFigure(new Point(x + dx * 24, y + dy * step), false, false);
                            path.LineTo(new Point(x + dx * step, y + dy * step), true, false);
                            path.LineTo(new Point(x + dx * step, y + dy * 24), true, false);
                        }
                    }
                    else
                    {
                        double px = x + dx * 9, py = y + dy * 9;
                        path.BeginFigure(new Point(px + dx * 29, py), false, false);
                        path.QuadraticBezierTo(new Point(px, py), new Point(px, py + dy * 29), true, false);
                        path.QuadraticBezierTo(new Point(px + dx * 15, py + dy * 15), new Point(px + dx * 29, py), true, false);
                    }
                }
            }
            shape.Freeze();
            g.DrawGeometry(null, pen, shape);
            if (palette.LightRail && weight == 2)
                foreach (var y in new[] { bounds.Top + 3, bounds.Bottom - 6 })
                    g.DrawRoundedRectangle(Palette.Fill(palette.Gold), null, new Rect(bounds.Left - 1, y, bounds.Width + 2, 5), 2, 2);
        }
    }

    /// Başlığın iki yanındaki dönem süslemesi.
    sealed class MuseumDecoration : FrameworkElement
    {
        readonly Palette palette;

        public MuseumDecoration(Palette palette)
        {
            this.palette = palette;
            IsHitTestVisible = false;
            ClipToBounds = true;
        }

        protected override void OnRender(DrawingContext g)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w < 40 || h < 10) return;
            switch (palette.Style)
            {
                case "japanese": Waves(g, w, h); break;
                case "artDeco": Rays(g, w, h); break;
                case "ottoman": case "persian": case "artNouveau": case "chinese": case "impressionism": Branches(g, w); break;
                case "baroque": case "renaissance": Curtains(g, w, h); break;
                default: Pattern(g, w, h); break;
            }
        }

        void Waves(DrawingContext g, double w, double h)
        {
            var pen = Palette.Line(palette.Gold, 0.8, 0.3);
            for (var row = 0; row < 3; row++)
                for (var x = -15.0; x < w + 15; x += 23)
                    for (var ring = 0; ring < 3; ring++)
                        g.DrawEllipse(null, pen, new Point(x, h - row * 8), 7 + ring * 3, 7 + ring * 3);
        }

        void Rays(DrawingContext g, double w, double h)
        {
            var pen = Palette.Line(palette.Gold, 1, 0.85);
            foreach (var x in new[] { 22, w - 22 })
                for (var i = -5; i <= 5; i++) g.DrawLine(pen, new Point(x, 0), new Point(x + i * 12, Math.Min(78, h)));
        }

        void Branches(DrawingContext g, double w)
        {
            var extent = Math.Min(w * 0.24, 200);
            var stem = Palette.Line(palette.Gold, 1.25, 0.58);
            var outline = Palette.Line(palette.Gold, 0.55, 0.56);
            var red = palette.Style == "chinese" || palette.Style == "ottoman" || palette.Style == "persian";
            var petalFill = Palette.Fill(red ? palette.Action : palette.Gold, 0.9);
            foreach (var edge in new[] { 0, w })
            {
                double sign = edge == 0 ? 1 : -1;
                g.DrawGeometry(null, stem, Shape(p =>
                {
                    p.BeginFigure(new Point(edge, 18), false, false);
                    p.QuadraticBezierTo(new Point(edge + sign * extent * 0.5, 56), new Point(edge + sign * extent, 18), true, false);
                }));
                for (var i = 1; i <= 6; i++)
                {
                    double x = edge + i * sign * extent / 7, y = 18 + (i % 2 == 0 ? 14 : 25);
                    for (var petal = 0; petal < 5; petal++)
                    {
                        var angle = petal * 2 * Math.PI / 5;
                        g.DrawEllipse(petalFill, outline, new Point(x + Math.Cos(angle) * 4, y + Math.Sin(angle) * 4), 2.5, 2.5);
                    }
                }
            }
        }

        void Curtains(DrawingContext g, double w, double h)
        {
            foreach (var edge in new[] { 0, w })
            {
                double side = edge == 0 ? 1 : -1;
                g.DrawGeometry(Palette.Fill(palette.Action, 0.84), Palette.Line(palette.Gold, 1, 0.65), Shape(p =>
                {
                    p.BeginFigure(new Point(edge, 0), true, true);
                    p.LineTo(new Point(edge + side * Math.Min(120, w / 2), 0), true, false);
                    p.QuadraticBezierTo(new Point(edge + side * 21, h * 0.46), new Point(edge, h), true, false);
                }));
            }
        }

        void Pattern(DrawingContext g, double w, double h)
        {
            var pen = Palette.Line(palette.Gold, 1.1, 0.48);
            foreach (var edge in new[] { 0, w })
            {
                double inward = edge == 0 ? 1 : -1, width = Math.Min(165, w * 0.21);
                Func<double, double, Point> at = (x, y) => new Point(edge + inward * x * width, y * h);
                switch (palette.Style)
                {
                    case "classical": case "neoclassical": case "realism":
                        for (var i = 0; i < 5; i++)
                        {
                            var x = i * 0.15 + 0.08;
                            g.DrawLine(pen, at(x, 0.17), at(x, 0.86));
                            g.DrawLine(pen, at(x - 0.04, 0.18), at(x + 0.04, 0.18));
                        }
                        g.DrawLine(pen, at(0, 0.12), at(0.76, 0.12));
                        g.DrawLine(pen, at(0, 0.89), at(0.76, 0.89));
                        break;
                    case "medieval": case "byzantine": case "symbolism":
                        g.DrawGeometry(null, pen, Shape(p =>
                        {
                            for (var i = 0; i < 4; i++)
                            {
                                var x = i * 0.19 + 0.06;
                                p.BeginFigure(at(x, 0.9), false, false);
                                p.QuadraticBezierTo(at(x, 0.4), at(x + 0.09, 0.18), true, false);
                                p.QuadraticBezierTo(at(x + 0.18, 0.4), at(x + 0.18, 0.9), true, false);
                            }
                        }));
                        break;
                    case "cubism": case "abstraction": case "futurism": case "expressionism": case "dada":
                        g.DrawGeometry(null, pen, Shape(p =>
                        {
                            for (var i = 0; i < 5; i++)
                            {
                                var x = i * 0.16;
                                p.BeginFigure(at(x, 0.03), false, false);
                                p.LineTo(at(x + 0.27, 0.83), true, false);
                                p.LineTo(at(x + 0.04, 0.63), true, false);
                                p.LineTo(at(x + 0.19, 0.11), true, false);
                            }
                        }));
                        break;
                    case "fauvism": case "neoimpressionism": case "postimpressionism": case "popArt":
                        var radius = palette.Style == "popArt" ? 4 : 2.4;
                        for (var i = 0; i < 22; i++) g.DrawEllipse(null, pen, at(i * 23 % 89 / 100.0, (i * 31 % 83 + 7) / 100.0), radius, radius);
                        break;
                    case "rococo": case "mannerism": case "preraphaelite": case "romanticism": case "surrealism":
                        g.DrawGeometry(null, pen, Shape(p =>
                        {
                            for (var i = 0; i < 4; i++)
                            {
                                var x = i * 0.12;
                                p.BeginFigure(at(x, 0.13), false, false);
                                p.BezierTo(at(x + 0.45, 0.05), at(x + 0.11, 0.95), at(x + 0.48, 0.73), true, false);
                            }
                        }));
                        break;
                    default: g.DrawLine(pen, at(0.05, 0.78), at(0.7, 0.78)); break;
                }
            }
        }

        static Geometry Shape(Action<StreamGeometryContext> draw)
        {
            var shape = new StreamGeometry();
            using (var path = shape.Open()) draw(path);
            shape.Freeze();
            return shape;
        }
    }
}
