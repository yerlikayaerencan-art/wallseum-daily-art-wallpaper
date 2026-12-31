using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Wallseum
{
    static class WallpaperImage
    {
        public static void Render(Artwork work, string file, Size size, bool caption, string language)
        {
            using (var image = new Bitmap(work.Image))
            using (var canvas = new Bitmap(size.Width, size.Height, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(canvas))
                {
                    var horizontal = (double)size.Width / size.Height > (double)image.Width / image.Height;
                    var strip = horizontal ? new Size(Math.Max(1, image.Width * 18 / 100), image.Height)
                                           : new Size(image.Width, Math.Max(1, image.Height * 18 / 100));
                    var first = EdgeColor(image, new Rectangle(Point.Empty, strip));
                    var last = EdgeColor(image, new Rectangle(new Point(image.Width - strip.Width, image.Height - strip.Height), strip));
                    var stage = new Rectangle(Point.Empty, size);
                    using (var brush = new LinearGradientBrush(stage, first, last, horizontal ? 0f : 90f)) g.FillRectangle(brush, stage);

                    var scale = Math.Min((double)size.Width / image.Width, (double)size.Height / image.Height);
                    int w = (int)Math.Round(image.Width * scale), h = (int)Math.Round(image.Height * scale);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    using (var edges = new ImageAttributes())
                    {
                        edges.SetWrapMode(WrapMode.TileFlipXY);
                        g.DrawImage(image, new Rectangle((size.Width - w) / 2, (size.Height - h) / 2, w, h),
                                    0, 0, image.Width, image.Height, GraphicsUnit.Pixel, edges);
                    }
                    if (caption)
                    {
                        var palette = Palette.Of(work.Movement);
                        var right = size.Width * 0.958f;
                        var bottom = size.Height * 0.944f;
                        var points = Math.Max(12f, Math.Min(size.Width, size.Height) * 0.025f);
                        var style = palette.Italic ? FontStyle.Italic : palette.Bold ? FontStyle.Bold : FontStyle.Regular;
                        Draw(g, work.Artist(language) + " · " + work.Year(language), "Segoe UI Semibold", FontStyle.Regular, points * 0.68f, right, bottom, size.Width * 0.7f);
                        Draw(g, work.Title(language), palette.FaceName, style, points, right, bottom - points * 1.06f, size.Width * 0.7f);
                    }
                }
                Store.Replace(file, staging =>
                {
                    using (var options = new EncoderParameters(1))
                    {
                        options.Param[0] = new EncoderParameter(Encoder.Quality, 92L);
                        canvas.Save(staging, ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid), options);
                    }
                });
            }
        }

        static Color EdgeColor(Bitmap image, Rectangle strip)
        {
            using (var sample = new Bitmap(12, 12, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(sample))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(image, new Rectangle(0, 0, 12, 12), strip, GraphicsUnit.Pixel);
                }
                double r = 0, gr = 0, b = 0;
                for (var i = 0; i < 144; i++) { var c = sample.GetPixel(i % 12, i / 12); r += c.R; gr += c.G; b += c.B; }
                Func<double, double, int> mix = (sum, neutral) => (int)Math.Round(0.82 * sum / 144 + 0.18 * neutral * 255);
                return Color.FromArgb(mix(r, 0.56), mix(gr, 0.51), mix(b, 0.43));
            }
        }

        static void Draw(Graphics g, string text, string face, FontStyle style, float points, float right, float baseline, float maxWidth)
        {
            using (var family = Family(face))
            using (var format = new StringFormat(StringFormat.GenericTypographic))
            using (var path = new GraphicsPath())
            {
                if (!family.IsStyleAvailable(style)) style = new[] { FontStyle.Regular, FontStyle.Bold, FontStyle.Italic }.First(family.IsStyleAvailable);
                var ascent = points * family.GetCellAscent(style) / family.GetEmHeight(style);
                path.AddString(text, family, (int)style, points, new PointF(0, -ascent), format);
                var bounds = path.GetBounds();
                var fit = bounds.Width > maxWidth ? maxWidth / bounds.Width : 1f;
                using (var move = new Matrix(fit, 0, 0, fit, right - bounds.Right * fit, baseline)) path.Transform(move);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (var width = 7; width >= 1; width -= 2)
                    using (var shadow = new Pen(Color.FromArgb(42, 0, 0, 0), width * points / 22f) { LineJoin = LineJoin.Round }) g.DrawPath(shadow, path);
                g.FillPath(Brushes.White, path);
            }
        }

        static FontFamily Family(string face)
        {
            try { return new FontFamily(face); }
            catch (ArgumentException) { }
            try { return new FontFamily("Georgia"); }
            catch (ArgumentException) { return new FontFamily(GenericFontFamilies.Serif); }
        }
    }

    sealed class Monitor
    {
        public string Id;
        public Size Size;
    }

    /// Windows masaüstü. Birden çok ekranda her ekrana kendi görselini verir.
    static class Desktop
    {
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }

        [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDesktopWallpaper
        {
            void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor, [MarshalAs(UnmanagedType.LPWStr)] string file);
            [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor);
            [return: MarshalAs(UnmanagedType.LPWStr)] string GetMonitorDevicePathAt(uint index);
            uint GetMonitorDevicePathCount();
            [PreserveSig] int GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitor, out RECT rect);
            void SetBackgroundColor(uint color);
            uint GetBackgroundColor();
            void SetPosition(int position);
        }

        [ComImport, Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD")] class DesktopWallpaper { }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool SystemParametersInfo(uint action, uint size, string value, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool SystemParametersInfo(uint action, uint size, System.Text.StringBuilder value, uint flags);

        const int Fill = 4;

        static T Use<T>(Func<IDesktopWallpaper, T> work)
        {
            object com = new DesktopWallpaper();
            try { return work((IDesktopWallpaper)com); }
            finally { Marshal.ReleaseComObject(com); }
        }

        static bool Missing(Exception e) { return e is COMException || e is InvalidCastException || e is NotImplementedException; }

        public static List<Monitor> Monitors()
        {
            try
            {
                var found = Use(desktop =>
                {
                    var list = new List<Monitor>();
                    for (uint i = 0, count = desktop.GetMonitorDevicePathCount(); i < count; i++)
                    {
                        var id = desktop.GetMonitorDevicePathAt(i);
                        RECT r;
                        // Çıkarılmış ekranlar listede kalır ama alanları yoktur.
                        if (desktop.GetMonitorRECT(id, out r) == 0 && r.Right > r.Left && r.Bottom > r.Top)
                            list.Add(new Monitor { Id = id, Size = new Size(r.Right - r.Left, r.Bottom - r.Top) });
                    }
                    return list;
                });
                if (found.Count > 0) return found;
            }
            catch (Exception e) when (Missing(e)) { }
            return new List<Monitor> { new Monitor { Size = System.Windows.Forms.Screen.PrimaryScreen.Bounds.Size } };
        }

        public static string Current(Monitor monitor)
        {
            if (monitor.Id != null)
            {
                try { return Use(desktop => desktop.GetWallpaper(monitor.Id)); }
                catch (Exception e) when (Missing(e)) { return null; }
            }
            var text = new System.Text.StringBuilder(1024);
            return SystemParametersInfo(0x73, (uint)text.Capacity, text, 0) ? text.ToString() : null;
        }

        /// Değişikliği geri okuyarak doğrular.
        public static bool Set(Monitor monitor, string file)
        {
            if (monitor.Id != null)
            {
                try
                {
                    Use(desktop => { desktop.SetPosition(Fill); desktop.SetWallpaper(monitor.Id, file); return true; });
                }
                catch (Exception e) when (Missing(e)) { return false; }
            }
            else
            {
                using (var key = Registry.CurrentUser.CreateSubKey(@"Control Panel\Desktop"))
                {
                    key.SetValue("WallpaperStyle", "10");
                    key.SetValue("TileWallpaper", "0");
                }
                if (!SystemParametersInfo(0x14, 0, file, 3)) return false;
            }
            return string.Equals(Current(monitor), file, StringComparison.OrdinalIgnoreCase);
        }
    }

    static class Cache
    {
        static readonly Regex Rebuildable = new Regex(@"^desktop-v\d+-\d+-\d+x\d+\.jpg$");

        public static bool IsManaged(string directory, string file)
        {
            return !string.IsNullOrEmpty(file) &&
                   string.Equals(Path.GetDirectoryName(file), directory, StringComparison.OrdinalIgnoreCase) &&
                   Rebuildable.IsMatch(Path.GetFileName(file));
        }

        /// Yalnızca yeniden üretilebilen eski kopyaları siler. Kişisel ve bilinmeyen dosyalara dokunmaz.
        public static void Prune(string directory, ICollection<string> keep, DateTime cutoffUtc)
        {
            foreach (var file in Directory.GetFiles(directory))
            {
                if (keep.Contains(Path.GetFileName(file)) || !Rebuildable.IsMatch(Path.GetFileName(file))
                    || File.GetLastWriteTimeUtc(file) >= cutoffUtc) continue;
                try { File.Delete(file); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }
}
