using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Wallseum
{
    /// Küçük görseller için en çok 12 MB tutan önbellek.
    static class Thumbnails
    {
        const int Limit = 12 * 1024 * 1024;
        static readonly LinkedList<KeyValuePair<string, BitmapSource>> recent = new LinkedList<KeyValuePair<string, BitmapSource>>();
        static int total;

        static int Cost(BitmapSource image) { return image.PixelWidth * image.PixelHeight * 4; }

        public static BitmapSource Load(string file, int pixels)
        {
            var key = pixels + "|" + file;
            lock (recent)
                for (var node = recent.First; node != null; node = node.Next)
                    if (node.Value.Key == key) { recent.Remove(node); recent.AddFirst(node); return node.Value.Value; }
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.IgnoreImageCache;
            image.DecodePixelWidth = pixels;
            image.UriSource = new Uri(file);
            image.EndInit();
            image.Freeze();
            lock (recent)
            {
                recent.AddFirst(new KeyValuePair<string, BitmapSource>(key, image));
                total += Cost(image);
                while (total > Limit && recent.Count > 1) { total -= Cost(recent.Last.Value.Value); recent.RemoveLast(); }
            }
            return image;
        }

        public static void Clear() { lock (recent) { recent.Clear(); total = 0; } }
    }

    sealed class MuseumWindow : Window
    {
        static readonly FontFamily Serif = new FontFamily("Georgia, Times New Roman");
        static readonly FontFamily Sans = new FontFamily("Segoe UI, Arial");
        static readonly ControlTemplate Bare = new ControlTemplate(typeof(Button)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) };

        static readonly Dictionary<string, Geometry> Icons = new Dictionary<string, Geometry>
        {
            { "explore", Geometry.Parse("M1,6 L8,1.5 L15,6 Z M1.5,14.5 H14.5 M3.5,6.5 V14 M6.5,6.5 V14 M9.5,6.5 V14 M12.5,6.5 V14") },
            { "works", Geometry.Parse("M1.5,4.5 H11.5 V13.5 H1.5 Z M4.5,4 V2 H14.5 V11 H12 M1.5,11.5 L5,8 L8,11 L9.5,9.5 L11.5,11.5") },
            { "periods", Geometry.Parse("M8,1.5 L14.5,5 L8,8.5 L1.5,5 Z M1.5,8 L8,11.5 L14.5,8 M1.5,11 L8,14.5 L14.5,11") },
            { "settings", Geometry.Parse("M1.5,4 H8 M12,4 H14.5 M1.5,11.5 H4 M8,11.5 H14.5 M12,4 A2,2 0 1 1 8,4 A2,2 0 1 1 12,4 M8,11.5 A2,2 0 1 1 4,11.5 A2,2 0 1 1 8,11.5") },
            { "previous", Geometry.Parse("M6,1 L1,6 L6,11") },
            { "next", Geometry.Parse("M1,1 L6,6 L1,11") }
        };

        static System.Windows.Shapes.Path Glyph(string name, Brush ink)
        {
            return new System.Windows.Shapes.Path { Data = Icons[name], Stroke = ink, StrokeThickness = 1.1, StrokeLineJoin = PenLineJoin.Round, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        }

        readonly Gallery gallery;
        Palette palette;
        string page = "explore", period, query = "";
        bool refreshing, dialogOpen;
        bool opening;
        readonly DispatcherTimer settled = new DispatcherTimer(DispatcherPriority.ContextIdle) { Interval = TimeSpan.FromMilliseconds(600) };

        public MuseumWindow(Gallery gallery)
        {
            this.gallery = gallery;
            Title = "Wallseum";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            FontFamily = Sans;
            FontSize = 13;
            UseLayoutRounding = true;
            Width = Math.Min(755, SystemParameters.WorkArea.Width - 16);
            Height = Math.Min(480, SystemParameters.WorkArea.Height - 16);
            gallery.Changed += Refresh;
            Closed += (s, e) => gallery.Changed -= Refresh;
            // Açılırken odak kısa süre başka programa kayabilir; pencere hemen kapanmasın.
            Deactivated += (s, e) => { if (!dialogOpen && !opening) Hide(); };
            settled.Tick += (s, e) => { settled.Stop(); opening = false; };
            Build();
        }

        public void Present()
        {
            var area = SystemParameters.WorkArea;
            Left = area.Right - Width - 8;
            Top = area.Bottom - Height - 8;
            opening = true;
            settled.Stop();
            Show();
            // Süre ilk çizimden sonra başlar; yavaş bilgisayarda da yeterli olur.
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)settled.Start);
            Topmost = true;
            Activate();
            Topmost = false;
        }

        public void Go(string target, string only = null) { page = target; period = only; query = ""; Build(); }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Key == Key.Escape) { Hide(); e.Handled = true; }
            else if (page == "explore" && !gallery.IsApplying && (e.Key == Key.Left || e.Key == Key.Right))
            {
                gallery.Move(e.Key == Key.Left ? -1 : 1);
                e.Handled = true;
            }
        }

        void Refresh()
        {
            if (refreshing) return;
            refreshing = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Render, (Action)(() => { refreshing = false; if (IsVisible) Build(); else stale = true; }));
        }

        bool stale;
        protected override void OnActivated(EventArgs e) { base.OnActivated(e); if (stale) Build(); }

        string T(string key) { return gallery.Text(key); }
        new string Language { get { return gallery.Language; } }

        public void Build()
        {
            stale = false;
            var work = gallery.Selected;
            palette = Palette.Of(work == null ? null : work.Movement);
            base.Language = XmlLanguage.GetLanguage(gallery.Language);

            var body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(108) });
            body.ColumnDefinitions.Add(new ColumnDefinition());
            body.Children.Add(Navigation());
            var content = new Border
            {
                Background = Palette.Fill(palette.Paper),
                Child = new Border { Background = Sheen(), Child = page == "works" ? Collection() : page == "periods" ? Periods() : page == "settings" ? SettingsPage() : Exhibit(work) }
            };
            TextElement.SetForeground(content, Palette.Fill(Palette.Ink));
            Grid.SetColumn(content, 1);
            body.Children.Add(content);

            var stack = new DockPanel { Margin = new Thickness(9) };
            var header = Header();
            DockPanel.SetDock(header, Dock.Top);
            stack.Children.Add(header);
            stack.Children.Add(body);
            var root = new Grid { Background = Palette.Fill(palette.Base) };
            root.Children.Add(stack);
            root.Children.Add(new MuseumBorder(palette, 2, 2) { Margin = new Thickness(5) });
            Content = root;
        }

        Brush Sheen()
        {
            var gold = palette.Gold;
            gold.A = 41;
            var brush = new LinearGradientBrush(Color.FromArgb(61, 255, 255, 255), gold, new Point(0, 0), new Point(1, 1));
            brush.Freeze();
            return brush;
        }

        TextBlock Heading(string text, double size)
        {
            return new TextBlock { Text = text, FontFamily = palette.Face, FontStyle = palette.FontStyle, FontWeight = palette.FontWeight, FontSize = size, TextWrapping = TextWrapping.Wrap };
        }

        static Button Plain(UIElement content, string name, Action click)
        {
            var button = new Button { Template = Bare, Content = content, Cursor = Cursors.Hand, Foreground = Palette.Fill(Palette.Ink), HorizontalContentAlignment = HorizontalAlignment.Stretch };
            AutomationProperties.SetName(button, name);
            button.Click += (s, e) => click();
            return button;
        }

        static Button Standard(string text, Action click)
        {
            var button = new Button { Content = text, Padding = new Thickness(12, 5, 12, 5) };
            button.Click += (s, e) => click();
            return button;
        }

        FrameworkElement Header()
        {
            var ink = Palette.Fill(palette.LightRail ? Palette.Ink : palette.Paper);
            var line = Palette.Fill(palette.Gold, 0.6);
            var grid = new Grid { Height = 58, Background = Palette.Fill(palette.LightRail ? palette.Paper : palette.Base) };
            grid.Children.Add(new MuseumDecoration(palette));

            var row = new Grid { Margin = new Thickness(46, 0, 46, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition());
            var left = new Border { Height = 1, Background = line };
            var right = new Border { Height = 1, Background = line };
            Grid.SetColumn(right, 2);
            var titles = new StackPanel { Margin = new Thickness(17, 0, 17, 0), VerticalAlignment = VerticalAlignment.Center };
            var script = palette.Style == "chinese" ? "藝術館" : palette.Style == "japanese" ? "美術館" : null;
            if (script != null)
                titles.Children.Add(new TextBlock { Text = script, FontFamily = new FontFamily(palette.Style == "chinese" ? "SimSun, Microsoft YaHei" : "Yu Mincho, MS Mincho, Yu Gothic"), FontSize = 21, Foreground = ink, HorizontalAlignment = HorizontalAlignment.Center });
            var title = Heading(T(palette.Style == "artDeco" ? "museum" : "artScreen"), script != null ? 15 : 27);
            title.Foreground = ink;
            title.HorizontalAlignment = HorizontalAlignment.Center;
            titles.Children.Add(title);
            Grid.SetColumn(titles, 1);
            row.Children.Add(left); row.Children.Add(titles); row.Children.Add(right);
            grid.Children.Add(row);
            return grid;
        }

        FrameworkElement Navigation()
        {
            var panel = new StackPanel { Margin = new Thickness(9) };
            foreach (var item in new[] { "explore", "works", "periods", "settings" })
            {
                var active = page == item;
                var ink = Palette.Fill(active ? (palette.LightRail ? Colors.White : Palette.Ink) : palette.LightRail ? Palette.Ink : palette.Paper);
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 9, 4, 9) };
                var icon = Glyph(item, ink);
                icon.Margin = new Thickness(0, 0, 6, 0);
                row.Children.Add(icon);
                row.Children.Add(new TextBlock { Text = T(item), FontSize = 11.5, FontWeight = FontWeights.Medium, Foreground = ink, VerticalAlignment = VerticalAlignment.Center });
                var cell = new Grid { Background = Brushes.Transparent };
                if (active)
                {
                    cell.Children.Add(new Border { CornerRadius = new CornerRadius(5), Background = Palette.Fill(palette.LightRail ? palette.Action : palette.Paper) });
                    cell.Children.Add(new MuseumBorder(palette, 1));
                }
                cell.Children.Add(row);
                var target = item;
                var button = Plain(cell, T(item), () => Go(target));
                button.Margin = new Thickness(0, 0, 0, 8);
                panel.Children.Add(button);
            }
            return new Border { Background = Palette.Fill(palette.LightRail ? palette.Paper : palette.Base), Child = panel };
        }

        Grid Picture(Artwork work, bool large)
        {
            var chinese = work.Movement == "chinese";
            var frame = new Grid { Background = Palette.Fill(palette.Gold, 0.32) };
            var mat = new Border { Margin = new Thickness(chinese ? 5 : 8), Background = Palette.Fill(palette.Base, chinese ? 0.13 : 0.92) };
            var image = new Image { Stretch = Stretch.Uniform, Margin = new Thickness(9) };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            AutomationProperties.SetName(image, work.Title(Language));
            mat.Child = image;
            frame.Children.Add(mat);
            frame.Children.Add(new MuseumBorder(palette, chinese ? 2 : 4));
            if (large)
            {
                try { image.Source = Thumbnails.Load(work.Preview, 740); }
                catch (Exception e) when (!(e is OutOfMemoryException)) { }
            }
            else
            {
                var file = work.Preview;
                Task.Run(() => Thumbnails.Load(file, 240)).ContinueWith(t => { if (t.Status == TaskStatus.RanToCompletion) image.Source = t.Result; else t.Exception.Handle(x => true); },
                    TaskScheduler.FromCurrentSynchronizationContext());
            }
            return frame;
        }

        FrameworkElement Exhibit(Artwork work)
        {
            if (work == null) return new TextBlock { Text = gallery.Message ?? T("unavailable"), Margin = new Thickness(25), TextWrapping = TextWrapping.Wrap };
            var grid = new Grid { Margin = new Thickness(12) };
            grid.RowDefinitions.Add(new RowDefinition());
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(53) });
            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(13) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(246) });
            top.Children.Add(Picture(work, true));
            var details = new ScrollViewer { Content = Details(work), VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            Grid.SetColumn(details, 2);
            top.Children.Add(details);
            grid.Children.Add(top);

            var bar = new DockPanel { Margin = new Thickness(0, 14, 0, 0), IsEnabled = !gallery.IsApplying };
            bar.Children.Add(Arrow(-1));
            bar.Children.Add(Arrow(1));
            var apply = Standard(T(gallery.IsApplying ? "applying" : "apply"), async () => await gallery.Apply(gallery.Selected, false));
            apply.HorizontalAlignment = HorizontalAlignment.Right;
            apply.VerticalAlignment = VerticalAlignment.Center;
            bar.Children.Add(apply);
            Grid.SetRow(bar, 1);
            grid.Children.Add(bar);
            return grid;
        }

        Button Arrow(int offset)
        {
            var circle = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(17), BorderThickness = new Thickness(1), BorderBrush = Palette.Fill(palette.Gold), Background = Brushes.Transparent };
            circle.Child = Glyph(offset < 0 ? "previous" : "next", Palette.Fill(Palette.Ink));
            var button = Plain(circle, T(offset < 0 ? "previous" : "next"), () => gallery.Move(offset));
            button.Margin = new Thickness(0, 0, 10, 0);
            return button;
        }

        FrameworkElement Details(Artwork work)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 8, 8) };
            Action<FrameworkElement, double> add = (item, gap) => { item.Margin = new Thickness(0, 0, 0, gap); panel.Children.Add(item); };
            add(Heading(work.Title(Language), 25), 12);
            add(new TextBlock { Text = work.Artist(Language) + " · " + work.Year(Language), FontFamily = Serif, FontSize = 13, TextWrapping = TextWrapping.Wrap }, 12);
            add(new Border
            {
                CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), BorderBrush = Palette.Fill(palette.Gold),
                Padding = new Thickness(11, 4, 11, 5), HorizontalAlignment = HorizontalAlignment.Left,
                Child = new TextBlock { Text = gallery.MovementName(work.Movement), FontSize = 12 }
            }, 13);
            add(new Border { Height = 1, Background = Palette.Fill(palette.Gold, 0.75) }, 13);
            add(Heading(T("story"), 18), 10);
            add(new TextBlock { Text = work.Note(Language), FontFamily = Serif, FontSize = 13, LineHeight = 19, TextWrapping = TextWrapping.Wrap }, 13);

            var links = new TextBlock { FontSize = 11, TextWrapping = TextWrapping.Wrap };
            links.Inlines.Add(Link(new Run(T("museumRecord")), work.StorySource ?? work.Museum));
            if (work.StorySource != null && work.StorySource != work.Museum)
            {
                links.Inlines.Add(new Run("     "));
                links.Inlines.Add(Link(new Run(T("imageSource")), work.Museum));
            }
            add(links, 13);
            if (work.Sources != null && work.Sources.Count > 0)
            {
                add(Heading(T("sources"), 14), 6);
                for (var i = 0; i < work.Sources.Count; i++)
                {
                    var source = work.Sources[i];
                    var text = new Span(new Run((i + 1) + ". " + source.Title + ". "));
                    text.Inlines.Add(new Italic(new Run(source.Publisher)));
                    var line = new TextBlock { FontFamily = Serif, FontSize = 11, TextWrapping = TextWrapping.Wrap };
                    line.Inlines.Add(Link(text, source.Url));
                    add(line, 6);
                }
            }
            if (gallery.Message != null) add(new TextBlock { Text = gallery.Message, FontSize = 11, TextWrapping = TextWrapping.Wrap }, 0);
            return panel;
        }

        Hyperlink Link(Inline text, string address)
        {
            var link = new Hyperlink(text) { Foreground = Palette.Fill(palette.Action), TextDecorations = null, ToolTip = address };
            link.Click += (s, e) => Open(address);
            return link;
        }

        static void Open(string address)
        {
            try { Process.Start(new ProcessStartInfo(address) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception) { }
        }

        public List<Artwork> Filtered()
        {
            var needle = query.Trim();
            var compare = CultureInfo.GetCultureInfo(Language).CompareInfo;
            const CompareOptions loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            return gallery.Works.Where(w => (period == null || period == w.Movement) &&
                (needle.Length == 0 || new[] { w.Title(Language), w.PlainTitle, w.Artist(Language), w.PlainArtist, gallery.MovementName(w.Movement) }
                    .Any(x => compare.IndexOf(x, needle, loose) >= 0))).ToList();
        }

        public void Search(string text) { query = text; }

        FrameworkElement Collection()
        {
            var dock = new DockPanel { Margin = new Thickness(22, 18, 12, 14) };
            var top = new DockPanel { Margin = new Thickness(0, 0, 10, 12) };
            var box = new TextBox { Text = query, Width = 220, Padding = new Thickness(5, 4, 5, 4), VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(box, T("search"));
            var hint = new TextBlock { Text = T("search"), Foreground = Brushes.Gray, FontSize = 12, Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
            var search = new Grid();
            search.Children.Add(box); search.Children.Add(hint);
            DockPanel.SetDock(search, Dock.Right);
            top.Children.Add(search);
            top.Children.Add(Heading(period == null ? T("works") : gallery.MovementName(period), 26));
            DockPanel.SetDock(top, Dock.Top);
            dock.Children.Add(top);

            var cards = new WrapPanel();
            var empty = new TextBlock { Text = T("empty"), Margin = new Thickness(0, 6, 0, 0) };
            var area = new Grid();
            area.Children.Add(new ScrollViewer { Content = cards, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            area.Children.Add(empty);
            dock.Children.Add(area);

            var all = new Dictionary<int, UIElement>();
            Action fill = () =>
            {
                hint.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                cards.Children.Clear();
                foreach (var work in Filtered())
                {
                    UIElement card;
                    if (!all.TryGetValue(work.Id, out card)) all[work.Id] = card = Card(work);
                    cards.Children.Add(card);
                }
                empty.Visibility = cards.Children.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            };
            box.TextChanged += (s, e) => { query = box.Text; fill(); };
            fill();
            return dock;
        }

        Button Card(Artwork work)
        {
            var stack = new StackPanel { Width = 131, Background = Brushes.Transparent };
            var picture = Picture(work, false);
            picture.Height = 100;
            stack.Children.Add(picture);
            stack.Children.Add(new TextBlock { Text = work.Title(Language), FontFamily = Serif, FontWeight = FontWeights.SemiBold, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 34, Margin = new Thickness(0, 6, 0, 3) });
            stack.Children.Add(new TextBlock { Text = work.Artist(Language), FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis });
            var button = Plain(stack, work.Title(Language), () => { page = "explore"; gallery.Select(work.Id); });
            button.Margin = new Thickness(0, 0, 10, 15);
            button.VerticalAlignment = VerticalAlignment.Top;
            return button;
        }

        FrameworkElement Periods()
        {
            var wrap = new WrapPanel { Margin = new Thickness(22, 22, 0, 10) };
            foreach (var movement in Texts.Movements.Keys.Where(m => gallery.Works.Any(w => w.Movement == m)))
            {
                var look = Palette.Of(movement);
                var name = gallery.MovementName(movement);
                var cell = new Grid { Width = 180, Height = 58, Background = Palette.Fill(look.Ground) };
                cell.Children.Add(new Border { BorderThickness = new Thickness(1), BorderBrush = Palette.Fill(look.Highlight, 0.68) });
                cell.Children.Add(new Border { BorderThickness = new Thickness(1), BorderBrush = Palette.Fill(look.Highlight, 0.36), Margin = new Thickness(4) });
                cell.Children.Add(new TextBlock
                {
                    Text = name, Foreground = Brushes.White, FontFamily = look.Face, FontStyle = look.FontStyle, FontWeight = look.FontWeight, FontSize = 16,
                    TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 0)
                });
                var target = movement;
                var button = Plain(cell, name, () =>
                {
                    page = "works"; period = target; query = "";
                    gallery.Select(gallery.Works.First(w => w.Movement == target).Id);
                });
                button.Margin = new Thickness(0, 0, 14, 14);
                wrap.Children.Add(button);
            }
            return new ScrollViewer { Content = wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        }

        FrameworkElement SettingsPage()
        {
            var panel = new StackPanel { Margin = new Thickness(25, 20, 25, 16) };
            Action<FrameworkElement> add = item => { item.Margin = new Thickness(0, 0, 0, 13); panel.Children.Add(item); };
            add(Heading(T("settings"), 30));

            var languages = new StackPanel { Orientation = Orientation.Horizontal };
            languages.Children.Add(new TextBlock { Text = T("language"), Margin = new Thickness(0, 0, 14, 0) });
            foreach (var option in new[] { "tr:Türkçe", "fr:Français", "en:English" })
            {
                var code = option.Substring(0, 2);
                var radio = new RadioButton { Content = option.Substring(3), IsChecked = Language == code, GroupName = "language", Margin = new Thickness(0, 0, 16, 0) };
                radio.Click += (s, e) => gallery.SetLanguage(code);
                languages.Children.Add(radio);
            }
            add(languages);

            var buttons = new WrapPanel();
            Action<string, Action, bool> button = (key, click, enabled) =>
            {
                var b = Standard(T(key), click);
                b.IsEnabled = enabled;
                b.Margin = new Thickness(0, 0, 8, 6);
                buttons.Children.Add(b);
            };
            button("lockFolder", () => Open(gallery.LockFolder), gallery.LockReady);
            button("lockSettings", () => Open("ms-settings:lockscreen"), true);
            button("wallpaperSettings", () => Open("ms-settings:personalization-background"), true);
            add(buttons);

            var daily = new CheckBox { Content = T("daily"), IsChecked = gallery.Settings.Automatic };
            daily.Click += (s, e) => gallery.SetAutomatic(daily.IsChecked == true);
            add(daily);
            if (gallery.Settings.NextChange != null)
                add(new TextBlock { Text = T("scheduled") + ": " + gallery.Settings.NextChange.Value.ToLocalTime().ToString("d MMMM yyyy HH:mm", CultureInfo.GetCultureInfo(Language)) });
            var login = new CheckBox { Content = T("login"), IsChecked = Login.Enabled };
            login.Click += (s, e) => gallery.SetLogin(login.IsChecked == true);
            add(login);

            var personal = Standard(T("personal"), PickPersonal);
            personal.HorizontalAlignment = HorizontalAlignment.Left;
            personal.IsEnabled = !gallery.IsApplying;
            add(personal);
            if (gallery.Message != null) add(new TextBlock { Text = gallery.Message, FontSize = 11, TextWrapping = TextWrapping.Wrap });
            var quit = Standard(T("quit"), () => Application.Current.Shutdown());
            quit.HorizontalAlignment = HorizontalAlignment.Left;
            add(quit);
            return new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        }

        async void PickPersonal()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Title = T("personal"), Filter = "JPEG, PNG, BMP, TIFF|*.jpg;*.jpeg;*.png;*.bmp;*.tif;*.tiff" };
            dialogOpen = true;
            bool chosen;
            try { chosen = dialog.ShowDialog(this) == true; }
            finally { dialogOpen = false; }
            if (chosen) await gallery.ApplyPersonal(dialog.FileName);
        }
    }
}
