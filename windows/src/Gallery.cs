using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Wallseum
{
    sealed class Gallery : IDisposable
    {
        public readonly List<Artwork> Works = new List<Artwork>();
        public Settings Settings { get; private set; }
        public string Message { get; private set; }
        public bool IsApplying { get; private set; }
        public event Action Changed;

        readonly string directory;
        readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
        readonly DispatcherTimer rotation = new DispatcherTimer(DispatcherPriority.Background);
        readonly DispatcherTimer repair = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
        DateTime? retryAfter;
        readonly bool readable = true;
        string lockKey;
        Task lockTask = Task.FromResult(0);
        int? selected;

        public static string DefaultDirectory
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Wallseum"); }
        }

        string SettingsFile { get { return Path.Combine(directory, "settings.json"); } }
        public string LockFolder { get { return Path.Combine(directory, "Kilit Ekranı"); } }
        string LockImage { get { return Path.Combine(LockFolder, "Etkin Eser.jpg"); } }
        public bool LockReady { get { return File.Exists(LockImage); } }
        public Task Pending { get { return lockTask; } }

        public Gallery(string directory)
        {
            this.directory = directory;
            Settings = new Settings();
            try
            {
                Works = Store.Read<List<Artwork>>(Path.Combine(Store.Data, "Catalog.json"));
                if (File.Exists(SettingsFile)) Settings = Store.Read<Settings>(SettingsFile);
            }
            catch (Exception e)
            {
                // Okunamayan ayar dosyasının üzerine yazma.
                readable = false;
                Message = e.Message;
            }
            // Saat geriye alındıysa sonraki değişim en geç yarın olsun.
            var tomorrow = Settings.NextDate(DateTime.UtcNow);
            if (readable && Settings.Automatic && (Settings.NextChange ?? DateTime.MaxValue) > tomorrow)
            {
                Settings.NextChange = tomorrow;
                try { Save(Settings); } catch (Exception e) { Message = e.Message; }
            }
            selected = Works.Any(w => w.Id == Settings.Active) ? Settings.Active : Works.Select(w => (int?)w.Id).FirstOrDefault();
            rotation.Tick += (s, e) => CheckSchedule();
            repair.Tick += async (s, e) => { repair.Stop(); await Repair(); };
        }

        public void Start()
        {
            SystemEvents.PowerModeChanged += OnPower;
            SystemEvents.TimeChanged += OnClock;
            SystemEvents.DisplaySettingsChanged += OnDisplay;
            CheckSchedule();
            UpdateLockImage();
            if (Settings.Active != null) repair.Start();
        }

        public void Dispose()
        {
            rotation.Stop(); repair.Stop();
            SystemEvents.PowerModeChanged -= OnPower;
            SystemEvents.TimeChanged -= OnClock;
            SystemEvents.DisplaySettingsChanged -= OnDisplay;
        }

        void OnPower(object s, PowerModeChangedEventArgs e) { if (e.Mode == PowerModes.Resume) dispatcher.BeginInvoke((Action)CheckSchedule); }
        void OnClock(object s, EventArgs e) { dispatcher.BeginInvoke((Action)CheckSchedule); }
        void OnDisplay(object s, EventArgs e)
        {
            dispatcher.BeginInvoke((Action)(() => { retryAfter = null; CheckSchedule(); UpdateLockImage(); repair.Stop(); repair.Start(); }));
        }

        void Notify() { var handler = Changed; if (handler != null) handler(); }

        public string Language
        {
            get
            {
                if (Settings.Language != null) return Settings.Language;
                var system = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                return system == "tr" || system == "fr" ? system : "en";
            }
        }

        int LanguageIndex { get { return Language == "tr" ? 0 : Language == "fr" ? 1 : 2; } }
        public string Text(string key) { return Texts.All[key][LanguageIndex]; }
        public string MovementName(string movement) { return Texts.Movements[movement][LanguageIndex]; }

        public Artwork Selected { get { return Works.FirstOrDefault(w => w.Id == selected); } }

        public void Select(int id) { selected = id; Message = null; Notify(); }

        public void Move(int offset)
        {
            if (Works.Count == 0) return;
            var index = Math.Max(0, Works.FindIndex(w => w.Id == selected));
            Select(Works[(index + offset + Works.Count) % Works.Count].Id);
        }

        void Save(Settings updated)
        {
            if (!readable) throw new InvalidOperationException(Text("settingsFailed"));
            Store.Write(SettingsFile, updated);
            Settings = updated;
        }

        void Change(Action<Settings> edit)
        {
            try { var updated = Settings.Copy(); edit(updated); Save(updated); Message = null; }
            catch (Exception e) { Message = Text("settingsFailed") + " " + e.Message; }
        }

        public void SetLanguage(string language)
        {
            Change(s => s.Language = language);
            UpdateLockImage();
            Notify();
        }

        public void SetAutomatic(bool enabled)
        {
            Change(s => { s.Automatic = enabled; s.NextChange = enabled ? Settings.NextDate(DateTime.UtcNow) : (DateTime?)null; });
            retryAfter = null;
            Schedule();
            if (enabled && Settings.Automatic && !Login.Enabled) SetLogin(true);
            Notify();
        }

        public void SetLogin(bool enabled)
        {
            try { Login.Set(enabled); }
            catch (Exception e) { Message = Text("loginFailed") + " " + e.Message; }
            Notify();
        }

        void Schedule()
        {
            rotation.Stop();
            if (IsApplying || !readable || !Settings.Automatic || Settings.NextChange == null || Works.Count == 0) return;
            var due = Settings.NextChange.Value;
            if (retryAfter != null && retryAfter > due) due = retryAfter.Value;
            var wait = due - DateTime.UtcNow;
            if (wait < TimeSpan.FromSeconds(1)) wait = TimeSpan.FromSeconds(1);
            rotation.Interval = wait;
            rotation.Start();
        }

        public Artwork Due(DateTime utc)
        {
            if (IsApplying || !readable || !Settings.Automatic || Settings.NextChange == null || Settings.NextChange > utc
                || (retryAfter != null && retryAfter > utc) || Works.Count == 0) return null;
            return Works[(Works.FindIndex(w => w.Id == Settings.Active) + 1) % Works.Count];
        }

        async void CheckSchedule()
        {
            var next = Due(DateTime.UtcNow);
            if (next != null) await Apply(next, true);
            else Schedule();
        }

        string Target(Artwork work, System.Drawing.Size size)
        {
            return Path.Combine(directory, "desktop-v1-" + work.Id + "-" + size.Width + "x" + size.Height + ".jpg");
        }

        static void Ensure(Artwork work, string file, System.Drawing.Size size)
        {
            if (!File.Exists(file)) WallpaperImage.Render(work, file, size, false, "tr");
        }

        public async Task Apply(Artwork work, bool automatic)
        {
            if (IsApplying || work == null) return;
            IsApplying = true;
            Message = null;
            rotation.Stop();
            Notify();
            try
            {
                if (!readable) throw new InvalidOperationException(Text("settingsFailed"));
                var saved = Settings.Original;
                var result = await Task.Run(() =>
                {
                    var monitors = Desktop.Monitors();
                    if (saved == null) saved = KeepOriginal(monitors[0]);
                    foreach (var m in monitors) Ensure(work, Target(work, m.Size), m.Size);
                    return new { monitors.Count, Applied = monitors.Count(m => Desktop.Set(m, Target(work, m.Size))) };
                });
                if (result.Applied == 0) throw new InvalidOperationException(Text("notConfirmed"));
                var updated = Settings.Copy();
                updated.Original = saved;
                updated.Active = work.Id;
                if (updated.Automatic) updated.NextChange = Settings.NextDate(DateTime.UtcNow);
                Save(updated);
                retryAfter = null;
                selected = work.Id;
                Message = Text(result.Applied == result.Count ? "applied" : "partial");
                UpdateLockImage();
            }
            catch (Exception e)
            {
                if (automatic) retryAfter = DateTime.UtcNow.AddMinutes(30);
                Message = e.Message;
            }
            finally
            {
                IsApplying = false;
                Schedule();
                Notify();
            }
        }

        string KeepOriginal(Monitor monitor)
        {
            var current = Desktop.Current(monitor);
            if (string.IsNullOrEmpty(current) || !File.Exists(current) || Cache.IsManaged(directory, current)) return null;
            Directory.CreateDirectory(directory);
            var copy = Path.Combine(directory, "original-" + Guid.NewGuid().ToString("N") + Path.GetExtension(current));
            File.Copy(current, copy);
            return copy;
        }

        /// Ekran çözünürlüğü değişince etkin eseri yeni ölçüde hazırlar. Kullanıcının seçtiği başka görsele dokunmaz.
        async Task Repair()
        {
            var work = Works.FirstOrDefault(w => w.Id == Settings.Active);
            if (IsApplying || work == null) return;
            IsApplying = true;
            try
            {
                await Task.Run(() =>
                {
                    foreach (var m in Desktop.Monitors())
                    {
                        var current = Desktop.Current(m);
                        var target = Target(work, m.Size);
                        if (!Cache.IsManaged(directory, current) || string.Equals(current, target, StringComparison.OrdinalIgnoreCase)) continue;
                        Ensure(work, target, m.Size);
                        Desktop.Set(m, target);
                    }
                });
            }
            catch (Exception e) { Message = e.Message; }
            finally { IsApplying = false; CheckSchedule(); Notify(); }
        }

        public async Task ApplyPersonal(string source)
        {
            if (IsApplying) return;
            IsApplying = true;
            Notify();
            try
            {
                var saved = Settings.Original;
                var result = await Task.Run(() =>
                {
                    using (System.Drawing.Image.FromFile(source)) { }
                    var monitors = Desktop.Monitors();
                    if (saved == null) saved = KeepOriginal(monitors[0]);
                    Directory.CreateDirectory(directory);
                    var copy = Path.Combine(directory, "personal-" + Guid.NewGuid().ToString("N") + Path.GetExtension(source));
                    File.Copy(source, copy);
                    return new { monitors.Count, Applied = monitors.Count(m => Desktop.Set(m, copy)) };
                });
                if (result.Applied == 0) throw new InvalidOperationException(Text("notConfirmed"));
                var updated = Settings.Copy();
                updated.Original = saved; updated.Automatic = false; updated.NextChange = null; updated.Active = null;
                Save(updated);
                Message = Text(result.Applied == result.Count ? "applied" : "personalPartial");
            }
            catch (Exception e) { Message = e is OutOfMemoryException ? Text("unavailable") : e.Message; }
            finally { IsApplying = false; Schedule(); Notify(); }
        }

        void UpdateLockImage()
        {
            var work = Works.FirstOrDefault(w => w.Id == Settings.Active);
            if (work == null) return;
            var language = Language;
            var previous = lockTask;
            lockTask = Task.Run(async () =>
            {
                await previous;
                try
                {
                    var monitors = Desktop.Monitors();
                    var size = monitors[0].Size;
                    var key = work.Id + "-" + language + "-" + size;
                    if (key != lockKey || !File.Exists(LockImage))
                    {
                        WallpaperImage.Render(work, LockImage, size, true, language);
                        lockKey = key;
                    }
                    var keep = new HashSet<string>(monitors.Select(m => Path.GetFileName(Target(work, m.Size))));
                    foreach (var m in monitors) { var now = Desktop.Current(m); if (!string.IsNullOrEmpty(now)) keep.Add(Path.GetFileName(now)); }
                    Cache.Prune(directory, keep, DateTime.UtcNow.AddDays(-14));
                    await dispatcher.BeginInvoke((Action)Notify);
                }
                catch (Exception e)
                {
                    await dispatcher.BeginInvoke((Action)(() => { Message = Text("lockFailed") + " " + e.Message; Notify(); }));
                }
            });
        }
    }

    /// Oturum açılışında başlatma (yalnız bu kullanıcı için, yönetici izni gerekmez).
    static class Login
    {
        const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        const string Name = "Wallseum";

        static string Command { get { return "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\" --background"; } }

        public static bool Enabled
        {
            get
            {
                using (var run = Registry.CurrentUser.OpenSubKey(Run))
                using (var approved = Registry.CurrentUser.OpenSubKey(Approved))
                {
                    if (run == null || !string.Equals(run.GetValue(Name) as string, Command, StringComparison.OrdinalIgnoreCase)) return false;
                    // Görev Yöneticisi'nden kapatılmışsa ilk bayt tektir.
                    var state = approved == null ? null : approved.GetValue(Name) as byte[];
                    return state == null || state.Length == 0 || state[0] % 2 == 0;
                }
            }
        }

        public static void Set(bool enabled)
        {
            using (var run = Registry.CurrentUser.CreateSubKey(Run))
            {
                if (enabled) run.SetValue(Name, Command); else run.DeleteValue(Name, false);
            }
            using (var approved = Registry.CurrentUser.OpenSubKey(Approved, true))
                if (approved != null) approved.DeleteValue(Name, false);
        }
    }
}
