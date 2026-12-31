using System;
using System.IO;
using System.Linq;
using System.Runtime;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Wallseum
{
    static class Program
    {
        // Çalışan uygulamanın penceresi öne gelebilsin.
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool AllowSetForegroundWindow(int process);

        [STAThread]
        static int Main(string[] args)
        {
#if CHECKS
            return Checks.Run(args);
#else
            bool first;
            using (var mutex = new Mutex(true, @"Local\Wallseum.running", out first))
            using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Wallseum.show"))
            {
                // İkinci kez açılırsa çalışan uygulamanın penceresini göster.
                if (!first) { AllowSetForegroundWindow(-1); show.Set(); return 0; }
                var directory = Gallery.DefaultDirectory;
                Directory.CreateDirectory(directory);
                ProfileOptimization.SetProfileRoot(directory);
                ProfileOptimization.StartProfile("startup.profile");
                new Shell(directory, show, args.Contains("--background")).Run();
                GC.KeepAlive(mutex);
                return 0;
            }
#endif
        }
    }

    /// Bildirim alanındaki simge ve ona bağlı pencere.
    sealed class Shell : Application
    {
        readonly string directory;
        readonly EventWaitHandle show;
        readonly bool background;
        readonly DispatcherTimer idle = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(1) };
        Gallery gallery;
        MuseumWindow window;
        Forms.NotifyIcon tray;
        RegisteredWaitHandle waiting;
        int hiddenAt;

        public Shell(string directory, EventWaitHandle show, bool background)
        {
            this.directory = directory;
            this.show = show;
            this.background = background;
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            DispatcherUnhandledException += (s, e) =>
            {
                File.WriteAllText(Path.Combine(directory, "hata.txt"), DateTime.Now + "\r\n" + e.Exception);
            };
            idle.Tick += (s, e) => Release();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            gallery = new Gallery(directory);
            var menu = new Forms.ContextMenuStrip();
            menu.Opening += (s, a) =>
            {
                menu.Items.Clear();
                menu.Items.Add(gallery.Text("open"), null, (x, y) => Present());
                menu.Items.Add(gallery.Text("quit"), null, (x, y) => Shutdown());
                a.Cancel = false;
            };
            using (var stream = typeof(Shell).Assembly.GetManifestResourceStream("app.ico"))
                tray = new Forms.NotifyIcon { Icon = new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize), Text = "Wallseum", ContextMenuStrip = menu, Visible = true };
            tray.MouseUp += (s, a) =>
            {
                if (a.Button != Forms.MouseButtons.Left) return;
                // Simgeye tıklamak pencereyi önce gizler; aynı tıklama yeniden açmasın.
                if (window == null || (!window.IsVisible && unchecked(Environment.TickCount - hiddenAt) > 300)) Present();
            };
            waiting = ThreadPool.RegisterWaitForSingleObject(show, (s, t) => Dispatcher.BeginInvoke((Action)Present), null, -1, false);
            gallery.Start();
            if (!background) Present();
        }

        void Present()
        {
            idle.Stop();
            if (window == null)
            {
                window = new MuseumWindow(gallery);
                window.IsVisibleChanged += (s, e) => { if (!(bool)e.NewValue) { hiddenAt = Environment.TickCount; idle.Stop(); idle.Start(); } };
            }
            window.Present();
        }

        /// Pencere bir dakika kapalı kalınca görselleri bellekten bırakır.
        void Release()
        {
            idle.Stop();
            if (window == null || window.IsVisible) return;
            var old = window;
            window = null;
            old.Close();
            idle.Stop();
            Thumbnails.Clear();
            GC.Collect();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (waiting != null) waiting.Unregister(null);
            if (gallery != null) gallery.Dispose();
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            base.OnExit(e);
        }
    }
}
