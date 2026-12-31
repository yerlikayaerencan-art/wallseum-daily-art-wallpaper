using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Wallseum
{
    sealed class Palette
    {
        public readonly string Style;
        public readonly Color Base, Paper, Gold, Action, Ground, Highlight;
        public readonly string FaceName;
        public readonly bool Italic, Bold;
        public readonly FontFamily Face;
        public static readonly Color Ink = Color.FromRgb(41, 28, 19);
        public bool LightRail { get { return Style == "chinese"; } }

        Palette(string style, uint ground, uint paper, uint gold, uint action, uint periodGround, uint periodHighlight, string face)
        {
            Style = style;
            Base = Rgb(ground); Paper = Rgb(paper); Gold = Rgb(gold); Action = Rgb(action);
            Ground = Rgb(periodGround); Highlight = Rgb(periodHighlight);
            var parts = face.Split('|');
            FaceName = parts[0];
            Italic = parts.Length > 1 && parts[1] == "i";
            Bold = parts.Length > 1 && parts[1] == "b";
            Face = new FontFamily(FaceName + ", Georgia");
        }

        static Color Rgb(uint v) { return Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v); }

        public static Brush Fill(Color color, double opacity = 1)
        {
            var brush = new SolidColorBrush(color) { Opacity = opacity };
            brush.Freeze();
            return brush;
        }

        public static Pen Line(Color color, double width, double opacity = 1)
        {
            var pen = new Pen(Fill(color, opacity), width);
            pen.Freeze();
            return pen;
        }

        public FontStyle FontStyle { get { return Italic ? FontStyles.Italic : FontStyles.Normal; } }
        public FontWeight FontWeight { get { return Bold ? FontWeights.Bold : FontWeights.Normal; } }

        public static Palette Of(string movement)
        {
            Palette found;
            return movement != null && All.TryGetValue(movement, out found) ? found : All["gallery"];
        }

        static readonly Dictionary<string, Palette> All = new Dictionary<string, Palette>
        {
            // zemin, kâğıt, altın, vurgu, dönem zemini, dönem vurgusu, yazı tipi
            { "classical", new Palette("classical", 0x302722, 0xEFDBC2, 0xE5C092, 0x302722, 0x302722, 0xE5C092, "Palatino Linotype") },
            { "byzantine", new Palette("byzantine", 0x25283D, 0xEFDBC2, 0xF1C56E, 0x25283D, 0x25283D, 0xF1C56E, "Constantia") },
            { "medieval", new Palette("medieval", 0x33253B, 0xEFDBC2, 0xEFC177, 0x33253B, 0x33253B, 0xEFC177, "Cambria") },
            { "renaissance", new Palette("renaissance", 0x655343, 0xF0DEC6, 0xBA905F, 0x5C4933, 0x392B21, 0xE4C28D, "Palatino Linotype") },
            { "mannerism", new Palette("mannerism", 0x342837, 0xEFDBC2, 0xD7B7DF, 0x342837, 0x342837, 0xD7B7DF, "Constantia") },
            { "baroque", new Palette("baroque", 0x311815, 0xEDCE9C, 0xD3A352, 0x631F1D, 0x2D1B1D, 0xE6AF61, "Georgia") },
            { "rococo", new Palette("rococo", 0x3F2B36, 0xEFDBC2, 0xF3C0CB, 0x3F2B36, 0x3F2B36, 0xF3C0CB, "Constantia|i") },
            { "neoclassical", new Palette("neoclassical", 0x313538, 0xEFDBC2, 0xE8DCCE, 0x313538, 0x313538, 0xE8DCCE, "Cambria") },
            { "romanticism", new Palette("romanticism", 0x202A37, 0xEFDBC2, 0xBACEE7, 0x202A37, 0x202A37, 0xBACEE7, "Georgia|i") },
            { "realism", new Palette("realism", 0x342B22, 0xEFDBC2, 0xD9BC96, 0x342B22, 0x342B22, 0xD9BC96, "Georgia") },
            { "preraphaelite", new Palette("preraphaelite", 0x20322B, 0xEFDBC2, 0xD9C589, 0x20322B, 0x20322B, 0xD9C589, "Cambria") },
            { "impressionism", new Palette("impressionism", 0x506779, 0xF3DDC7, 0xCF9A59, 0x374D4A, 0x283443, 0xC9D7EF, "Palatino Linotype|i") },
            { "neoimpressionism", new Palette("neoimpressionism", 0x27352F, 0xEFDBC2, 0xDDDD99, 0x27352F, 0x27352F, 0xDDDD99, "Segoe UI Semibold") },
            { "postimpressionism", new Palette("postimpressionism", 0x222747, 0xEFDBC2, 0xF6CE7E, 0x222747, 0x222747, 0xF6CE7E, "Constantia") },
            { "symbolism", new Palette("symbolism", 0x34243E, 0xEFDBC2, 0xD7B9E4, 0x34243E, 0x34243E, 0xD7B9E4, "Cambria|i") },
            { "artNouveau", new Palette("artNouveau", 0x333D2B, 0xEBD2A4, 0xD6A564, 0x465238, 0x353522, 0xE6CA79, "Palatino Linotype|i") },
            { "fauvism", new Palette("fauvism", 0x452343, 0xEFDBC2, 0xF9B56C, 0x452343, 0x452343, 0xF9B56C, "Segoe UI Semibold") },
            { "expressionism", new Palette("expressionism", 0x3D2426, 0xEFDBC2, 0xF2A58E, 0x3D2426, 0x3D2426, 0xF2A58E, "Bahnschrift") },
            { "cubism", new Palette("cubism", 0x403729, 0xEFDBC2, 0xD3C4AC, 0x403729, 0x403729, 0xD3C4AC, "Trebuchet MS") },
            { "futurism", new Palette("futurism", 0x243139, 0xEFDBC2, 0xF7C28E, 0x243139, 0x243139, 0xF7C28E, "Trebuchet MS|i") },
            { "dada", new Palette("dada", 0x332E29, 0xEFDBC2, 0xDBCFBC, 0x332E29, 0x332E29, 0xDBCFBC, "Trebuchet MS|b") },
            { "surrealism", new Palette("surrealism", 0x252744, 0xEFDBC2, 0xE2B6CF, 0x252744, 0x252744, 0xE2B6CF, "Constantia|i") },
            { "abstraction", new Palette("abstraction", 0x302845, 0xEFDBC2, 0xE3C0FF, 0x302845, 0x302845, 0xE3C0FF, "Segoe UI Semibold") },
            { "artDeco", new Palette("artDeco", 0x191713, 0xEDDBBC, 0xDEB469, 0x302415, 0x191713, 0xDEB469, "Trebuchet MS") },
            { "popArt", new Palette("popArt", 0x342959, 0xEFDBC2, 0xFFCBDF, 0x342959, 0x342959, 0xFFCBDF, "Segoe UI Black") },
            { "minimalism", new Palette("minimalism", 0x2A3032, 0xEFDBC2, 0xD7DFE2, 0x2A3032, 0x2A3032, 0xD7DFE2, "Segoe UI Light") },
            { "ottoman", new Palette("ottoman", 0x173D43, 0xEBD0A6, 0xD6AA67, 0x782A25, 0x173D43, 0xD6AA67, "Palatino Linotype|i") },
            { "persian", new Palette("persian", 0x162C63, 0xF2DFBF, 0xDFA746, 0x263D77, 0x162C63, 0xDFA746, "Constantia|i") },
            { "chinese", new Palette("chinese", 0x5C6251, 0xF1DFC2, 0xA58050, 0x993926, 0x373C30, 0xDFBD88, "Palatino Linotype|i") },
            { "japanese", new Palette("japanese", 0x173744, 0xEED6AE, 0xBD9460, 0xA23521, 0x173744, 0xEED6AE, "Palatino Linotype") },
            { "gallery", new Palette("gallery", 0x292623, 0xEFDBC2, 0xDFBE9A, 0x292623, 0x292623, 0xDFBE9A, "Georgia") },
        };
    }
}
