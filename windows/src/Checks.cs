#if CHECKS
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Wallseum
{
    /// Yalnız denetim derlemesinde bulunur: -p:Checks=true. Kullanım: "Wallseum.exe" <boş klasör>
    static class Checks
    {
        static StreamWriter log;
        static int failed;

        static void Say(string text) { log.WriteLine(text); log.Flush(); }
        static void Must(bool ok, string what) { Say((ok ? "TAMAM  " : "HATA   ") + what); if (!ok) failed++; }

        static void Section(string name, Action work)
        {
            var clock = Stopwatch.StartNew();
            try { work(); } catch (Exception e) { failed++; Say("HATA   " + name + ": " + e); }
            Say("       " + name + " " + clock.ElapsedMilliseconds + " ms");
        }

        /// Arayüz iş parçacığını çalışır tutarak bekler.
        static void Wait(Func<bool> done, int seconds)
        {
            var end = DateTime.UtcNow.AddSeconds(seconds);
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(20) };
            timer.Tick += (s, e) => { if (done() || DateTime.UtcNow > end) { timer.Stop(); frame.Continue = false; } };
            timer.Start();
            Dispatcher.PushFrame(frame);
        }

        static void Shot(MuseumWindow window, string file)
        {
            var root = (FrameworkElement)window.Content;
            root.Measure(new Size(755, 480));
            root.Arrange(new Rect(0, 0, 755, 480));
            root.UpdateLayout();
            var image = new RenderTargetBitmap(1510, 960, 192, 192, PixelFormats.Pbgra32);
            image.Render(root);
            if (file == null) return;
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using (var stream = File.Create(file)) encoder.Save(stream);
        }

        public static int Run(string[] args)
        {
            var output = Path.GetFullPath(args[0]);
            Directory.CreateDirectory(output);
            log = new StreamWriter(Path.Combine(output, "rapor.txt"));
            var part = args.Length > 1 ? args[1] : "all";
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            Say(Environment.OSVersion + " / " + Environment.Version + " / 64 bit " + Environment.Is64BitProcess);
            if (part == "all" || part == "data") Data(output);
            if (part == "all" || part == "render") Render(output);
            if (part == "all" || part == "window") Windows(output);
            if (part == "all" || part == "memory") Memory(output);
            if (part == "all" || part == "show") Showing(output);
            if (part == "all" || part == "desktop") Apply(output);
            Say("en yüksek bellek " + Process.GetCurrentProcess().PeakWorkingSet64 / 1000000 + " MB");
            Say(failed == 0 ? "SONUÇ: hepsi geçti" : "SONUÇ: " + failed + " hata");
            log.Dispose();
            return failed;
        }

        static Gallery Open(string folder, Settings settings = null)
        {
            Directory.CreateDirectory(folder);
            if (settings != null) Store.Write(Path.Combine(folder, "settings.json"), settings);
            return new Gallery(folder);
        }

        static void Data(string output)
        {
            Section("katalog", () =>
            {
                var works = Open(Path.Combine(output, "a")).Works;
                Must(works.Count == 77 && works.Select(w => w.Id).Distinct().Count() == 77, "77 eser");
                Must(works.All(w => File.Exists(w.Image) && w.Preview.EndsWith("-preview.jpg")), "bütün görseller yerinde");
                Must(works.All(w => new[] { "tr", "fr", "en" }.Select(w.Note).Distinct().Count() == 3), "açıklamalar üç dilde");
                Must(works.All(w => w.Sources.Count > 0 && w.Sources.All(s => s.Url.StartsWith("https://"))), "kaynakça her eserde");
                Must(works.All(w => Texts.Movements.ContainsKey(w.Movement) && Palette.Of(w.Movement).Style == w.Movement), "dönem temaları");
                Must(works.First(w => w.Id == 500004).Year("en") == "c. 1665", "tarih çevirisi");
            });
            Section("ayarlar ve takvim", () =>
            {
                var folder = Path.Combine(output, "b");
                var g = Open(folder, new Settings { Language = "fr", Automatic = true, Active = 500002, NextChange = DateTime.UtcNow.AddMinutes(-5) });
                Must(g.Language == "fr" && g.Selected.Id == 500002, "kayıtlı ayar okundu");
                Must(g.Due(DateTime.UtcNow).Id == g.Works[g.Works.FindIndex(w => w.Id == 500002) + 1].Id, "geciken değişim sıradaki eseri verir");
                Must(g.Due(DateTime.UtcNow.AddHours(-1)) == null, "zamanı gelmeden değişmez");
                g.SetLanguage("en");
                Must(Store.Read<Settings>(Path.Combine(folder, "settings.json")).Language == "en", "dil kaydedildi");
                var far = Open(Path.Combine(output, "c"), new Settings { Automatic = true, NextChange = DateTime.UtcNow.AddDays(400) });
                Must(far.Settings.NextChange <= DateTime.UtcNow.AddDays(1).AddHours(2), "ileri kalmış takvim yarına çekildi");
                var last = Open(Path.Combine(output, "d"), new Settings { Automatic = true, Active = g.Works.Last().Id, NextChange = DateTime.UtcNow.AddMinutes(-1) });
                Must(last.Due(DateTime.UtcNow).Id == g.Works[0].Id, "son eserden başa döner");
                last.Move(1);
                Must(last.Selected.Id == g.Works[0].Id, "ok tuşu da başa döner");
                var broken = Path.Combine(output, "e", "settings.json");
                Directory.CreateDirectory(Path.GetDirectoryName(broken));
                File.WriteAllText(broken, "{bozuk");
                Open(Path.GetDirectoryName(broken)).SetLanguage("en");
                Must(File.ReadAllText(broken) == "{bozuk", "bozuk ayar dosyasının üstüne yazılmaz");
            });
            Section("önbellek temizliği", () =>
            {
                var folder = Path.Combine(output, "f");
                Directory.CreateDirectory(folder);
                foreach (var name in new[] { "desktop-v1-1-10x10.jpg", "desktop-v1-2-10x10.jpg", "personal-1.jpg", "original-1.jpg", "foto.jpg", "desktop-v1-3-10x10.jpg" })
                {
                    File.WriteAllText(Path.Combine(folder, name), "x");
                    if (name != "desktop-v1-3-10x10.jpg") File.SetLastWriteTimeUtc(Path.Combine(folder, name), DateTime.UtcNow.AddDays(-20));
                }
                Cache.Prune(folder, new HashSet<string> { "desktop-v1-2-10x10.jpg" }, DateTime.UtcNow.AddDays(-14));
                Must(Directory.GetFiles(folder).Length == 5 && !File.Exists(Path.Combine(folder, "desktop-v1-1-10x10.jpg")), "yalnız eski kopya silinir");
            });
            Section("arama", () =>
            {
                var g = Open(Path.Combine(output, "g"), new Settings { Language = "tr" });
                var w = new MuseumWindow(g);
                w.Search("cezanne"); var plain = w.Filtered().Count;
                w.Search("Cézanne"); Must(plain > 0 && plain == w.Filtered().Count, "aksansız arama");
                w.Search("yokböyleeser"); Must(w.Filtered().Count == 0, "sonuçsuz arama");
                w.Close();
            });
        }

        static void Render(string output)
        {
            var works = Open(Path.Combine(output, "h")).Works;
            Section("77 eser, 1280x720", () =>
            {
                var file = Path.Combine(output, "tmp.jpg");
                var ok = 0;
                foreach (var work in works)
                {
                    WallpaperImage.Render(work, file, new System.Drawing.Size(1280, 720), true, "fr");
                    using (var made = System.Drawing.Image.FromFile(file)) if (made.Width == 1280 && made.Height == 720) ok++;
                }
                Must(ok == 77, "bütün eserlerden duvar kâğıdı çıktı");
            });
            foreach (var id in new[] { 500004, 452111, 36491 })
                Section("4K " + id, () => WallpaperImage.Render(works.First(w => w.Id == id), Path.Combine(output, "duvar-" + id + ".jpg"), new System.Drawing.Size(3840, 2160), true, "tr"));
        }

        static void Windows(string output)
        {
            Section("pencere", () =>
            {
                var clock = Stopwatch.StartNew();
                var g = Open(Path.Combine(output, "i"), new Settings { Language = "tr" });
                var w = new MuseumWindow(g);
                Shot(w, null);
                Say("       açılış ve ilk çizim " + clock.ElapsedMilliseconds + " ms");
                var languages = new[] { "tr", "fr", "en" };
                var i = 0;
                foreach (var group in g.Works.GroupBy(x => x.Movement))
                {
                    g.SetLanguage(languages[i++ % 3]);
                    g.Select(group.First().Id);
                    w.Build();
                    Shot(w, Path.Combine(output, "tema-" + group.Key + ".png"));
                }
                g.SetLanguage("tr");
                foreach (var page in new[] { "works", "periods", "settings" })
                {
                    w.Go(page);
                    Wait(() => false, page == "works" ? 4 : 1);
                    Shot(w, Path.Combine(output, "sayfa-" + page + ".png"));
                }
                w.Go("explore");
                var times = new List<double>(); var built = new List<double>();
                for (var n = 0; n < 77; n++)
                {
                    clock.Restart(); g.Move(1); w.Build(); built.Add(clock.Elapsed.TotalMilliseconds); Shot(w, null); times.Add(clock.Elapsed.TotalMilliseconds);
                }
                times.Sort(); built.Sort();
                Say("       sayfa kurma orta " + built[38].ToString("0") + " ms");
                Say("       eser geçişi orta " + times[38].ToString("0") + " ms, en uzun " + times.Last().ToString("0") + " ms");
                w.Close();
            });
        }

        static void Showing(string output)
        {
            Section("gerçek pencere", () =>
            {
                var g = Open(Path.Combine(output, "l"), new Settings { Language = "tr" });
                var w = new MuseumWindow(g);
                w.Activated += (s, e) => Say("       etkin");
                w.Deactivated += (s, e) => Say("       etkin değil, görünür: " + w.IsVisible);
                w.Present();
                Wait(() => false, 2);
                Must(w.IsVisible && w.ActualWidth > 700 && w.ActualHeight > 400, "pencere açılınca açık kalıyor, etkin: " + w.IsActive);
                var area = SystemParameters.WorkArea;
                Must(w.Left + w.ActualWidth <= area.Right && w.Top + w.ActualHeight <= area.Bottom && w.Left >= area.Left && w.Top >= area.Top, "pencere ekranın içinde");
                g.Move(1);
                Wait(() => false, 1);
                w.Hide();
                g.Move(1);
                w.Present();
                Wait(() => false, 1);
                Must(w.IsVisible, "gizlenip yeniden açılıyor");
                w.Close();
            });
        }

        static void Memory(string output)
        {
            Section("bellek", () =>
            {
                var g = Open(Path.Combine(output, "k"));
                var w = new MuseumWindow(g);
                for (var n = 0; n < 77; n++) { g.Move(1); w.Build(); }
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                var before = GC.GetTotalMemory(true);
                for (var n = 0; n < 154; n++) { g.Move(1); w.Build(); }
                GC.Collect(); GC.WaitForPendingFinalizers();
                Must(GC.GetTotalMemory(true) - before < 15000000, "154 geçişte bellek birikmiyor");
                w.Close();
            });
        }

        static void Apply(string output)
        {
            Section("masaüstü", () =>
            {
                var folder = Path.Combine(output, "j");
                var g = Open(folder, new Settings { Language = "en" });
                var monitors = Desktop.Monitors();
                Say("       ekranlar: " + string.Join(", ", monitors.Select(m => (m.Id == null ? "tek " : "") + m.Size)));
                var done = g.Apply(g.Works.First(x => x.Id == 500004), false);
                Wait(() => done.IsCompleted && g.LockReady, 25);
                Wait(() => g.Pending.IsCompleted, 10);
                Say("       ileti: " + g.Message + " / şu anki: " + Desktop.Current(monitors[0]));
                Must(g.Settings.Active == 500004 && Cache.IsManaged(folder, Desktop.Current(monitors[0])), "duvar kâğıdı uygulandı ve doğrulandı");
                Must(g.LockReady, "kilit ekranı görseli hazır");
                var login = Login.Enabled;
                Login.Set(true); Must(Login.Enabled, "oturumla başlatma açıldı");
                Login.Set(false); Must(!Login.Enabled, "oturumla başlatma kapandı");
                if (login) Login.Set(true);
            });
        }
    }
}
#endif
