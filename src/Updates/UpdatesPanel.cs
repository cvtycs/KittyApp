using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace BowCursor
{
    public partial class MainWindow
    {
        UpdateStore store;
        bool checking;
        string updateMessage, repairOffer, repairReady;
        bool restartReady, restarting;
        Func<bool> launchUpdate;
        UpdateNotice notice;

        internal async void StartUpdates(UpdateStore userStore, Func<bool> launch = null)
        {
            store = userStore;
            launchUpdate = launch ?? (() => store.StartNewer(false, repairReady));
            if (UpdateStore.Elevated) return;
            // Avoid hashing the entire EXE on every focus change.
            Activated += (_, __) => { if (UpdatesPanel.IsVisible) RefreshUpdates(); };
            var timer = new DispatcherTimer { Interval = TimeSpan.FromHours(1) };
            timer.Tick += async (_, __) => await CheckRelease(false);
            Closed += (_, __) => timer.Stop();
            timer.Start();
            if (!store.Enabled) return;
            await ConfigureDaily(true);
            await CheckRelease(false);
        }

        async Task ConfigureDaily(bool enabled)
        {
            AutoCheck.IsEnabled = false;
            ScheduleStatus.Text = "";
            try
            {
                await Task.Run(() => DailySchedule.Set(store, enabled));
            }
            catch (Exception e)
            {
                ScheduleStatus.Text = enabled ? "Планировщик недоступен. Проверка продолжит работать при открытии хаба."
                    : "Проверка отключена, но задачу планировщика удалить не удалось.";
                ScheduleStatus.ToolTip = e.Message;
            }
            finally { AutoCheck.IsEnabled = true; }
        }

        void OpenUpdates(object sender, RoutedEventArgs e)
        {
            RefreshUpdates();
            ShowPanel(UpdatesPanel, "Обновления");
        }

        void RefreshUpdates()
        {
            VersionText.Text = "KittyApp " + Releases.Display(UpdateStore.Current);
            AutoCheck.IsChecked = store?.Enabled ?? true;
            string digest = null;
            var local = store?.Installed(out digest);
            restartReady = local != null && (local > UpdateStore.Current ||
                (local == UpdateStore.Current && repairReady != null && digest == repairReady));
            UpdateDot.Visibility = restartReady ? Visibility.Visible : Visibility.Collapsed;
            var last = store?.LastCheck;
            CheckStatus.Text = checking ? "Ищем обновления на GitHub…" :
                restartReady ? "Версия " + Releases.Display(local) + " установлена и готова к запуску." :
                updateMessage ?? (last == null ? "Источник обновлений — cvtycs/KittyApp" :
                "Последняя проверка " + last.Value.ToString("dd.MM.yyyy в HH:mm"));
            CheckNow.Content = checking ? "Проверяю…" : restartReady ? "Перезапустить KittyApp" :
                repairOffer != null ? "Установить сборку GitHub" : "Проверить сейчас";
            CheckNow.IsEnabled = store != null && !checking;
            if (UpdateStore.Elevated)
            {
                ScheduleStatus.Text = "Для обновления откройте приложение без прав администратора.";
                CheckNow.IsEnabled = AutoCheck.IsEnabled = false;
            }
        }

        async void ToggleUpdates(object sender, RoutedEventArgs e)
        {
            if (store == null) return;
            try
            {
                store.Enabled = AutoCheck.IsChecked == true;
                await ConfigureDaily(store.Enabled);
                if (store.Enabled) await CheckRelease(false);
            }
            catch (Exception error) { ScheduleStatus.Text = error.Message; }
            RefreshUpdates();
        }

        async Task CheckRelease(bool manual)
        {
            if (store == null || checking || (!manual && (!store.Enabled || !store.Due))) return;
            checking = true;
            RefreshUpdates();
            try
            {
                var accepted = manual ? repairOffer : null;
                var result = await Releases.CheckBuild(store, manual, accepted);
                if (!manual && result.Version == null && (repairOffer != null || repairReady != null)) return;
                repairOffer = result.Version == null ? result.Digest : null;
                repairReady = result.Version == null ? null : result.Digest;
                updateMessage = repairOffer != null
                    ? "Номер версии совпадает, но сборка на GitHub отличается. Можно заменить установленную копию, сохранив настройки."
                    : "У вас последняя версия. Проверено " + DateTime.Now.ToString("dd.MM.yyyy в HH:mm") + ".";
                if (result.Version != null && IsLoaded && result.Version > UpdateStore.Current) ShowUpdate(result.Version);
            }
            catch (InvalidDataException e) { updateMessage = e.Message; }
            catch (Exception)
            {
                updateMessage = "Обновление недоступно. Проверьте подключение и повторите позже.";
            }
            finally
            {
                checking = false;
                RefreshUpdates();
            }
        }

        internal UpdateNotice ShowUpdate(Version version)
        {
            notice?.Close();
            var popup = new UpdateNotice(version, RestartForUpdate) { Owner = this, Opacity = Opacity };
            notice = popup;
            popup.Closed += (_, __) => notice = null;
            popup.Show();
            return popup;
        }

        internal bool RestartForUpdate()
        {
            if (busy || checking || restarting || launchUpdate == null || !IsLoaded || !IsVisible) return false;
            restarting = true;
            try
            {
                if (!launchUpdate())
                {
                    RefreshUpdates();
                    return false;
                }
                // Closing the owner also closes the notification. The next
                // process waits for this hub to leave before showing its own.
                Close();
                return true;
            }
            catch (Exception error)
            {
                CheckStatus.Text = error.Message;
                return false;
            }
            finally { restarting = false; }
        }

        async void CheckClick(object sender, RoutedEventArgs e)
        {
            if (restartReady) RestartForUpdate();
            else await CheckRelease(true);
        }

        void ReleasePage(object sender, RoutedEventArgs e) => UpdateNotice.OpenRelease(null);
    }
}
