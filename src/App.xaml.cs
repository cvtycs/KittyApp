using System;
using System.Runtime.CompilerServices;
using System.Windows;

[assembly: InternalsVisibleTo("Tests")]
namespace BowCursor
{
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            AppLanguage.Load(SchemeManager.UserFolder);
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            if (MachineFolders.Handle(e.Args, out int result)) { Shutdown(result); return; }
            var store = UpdateStore.User();
            if (e.Args.Length > 0 && e.Args[0] == CompanionStartup.Argument)
            {
                try { if (CompanionStartup.User().Run()) return; }
                catch (Exception error) { MessageBox.Show(error.Message, Strings.DecorTitle); }
                Shutdown();
                return;
            }
            if (Installation.HandleStartup(store, e.Args)) { Shutdown(); return; }
            bool daily = e.Args.Length == 1 && e.Args[0] == DailySchedule.Argument;
            if (daily && (!store.Enabled || UpdateStore.Elevated)) { Shutdown(); return; }
            try
            {
                if (store.StartNewer(daily)) { Shutdown(); return; }
            }
            catch (Exception) { /* The original copy is still usable offline. */ }
            if (!daily)
            {
                if (!HubInstance.Launch(store, () =>
                {
                    if (!Installation.Prepare(store, false)) return false;
                    var window = new MainWindow();
                    UpdateDisplay.Restore(window, e.Args);
                    MainWindow = window;
                    ShutdownMode = ShutdownMode.OnMainWindowClose;
                    window.Show();
                    window.ResumeDecorations();
                    window.StartUpdates(store);
                    return true;
                })) Shutdown();
                return;
            }
            if (!Installation.Prepare(store, true)) { Shutdown(); return; }
            try
            {
                var version = await Releases.Check(store, false);
                if (version != null)
                {
                    var notice = new UpdateNotice(version);
                    notice.Closed += (_, __) => Shutdown();
                    notice.Show();
                    return;
                }
            }
            catch (Exception) { /* A missed daily check is retried at the next launch. */ }
            Shutdown();
        }
    }
}
