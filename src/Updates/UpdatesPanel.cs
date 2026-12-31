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
        string updateMessage;
        bool restartReady;

        internal async void StartUpdates(UpdateStore userStore)
        {
            store = userStore;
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
            var local = store?.Installed();
            restartReady = local != null && local > UpdateStore.Current;
            UpdateDot.Visibility = restartReady ? Visibility.Visible : Visibility.Collapsed;
            var last = store?.LastCheck;
            CheckStatus.Text = checking ? "Ищем обновления на GitHub…" :
                restartReady ? "Версия " + Releases.Display(local) + " установлена и готова к запуску." :
                updateMessage ?? (last == null ? "Источник обновлений — cvtycs/KittyApp" :
                "Последняя проверка " + last.Value.ToString("dd.MM.yyyy в HH:mm"));
            CheckNow.Content = checking ? "Проверяю…" : restartReady ? "Перезапустить KittyApp" : "Проверить сейчас";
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
                var version = await Releases.Check(store, manual);
                updateMessage = "У вас последняя версия. Проверено " + DateTime.Now.ToString("dd.MM.yyyy в HH:mm") + ".";
                if (version != null && IsLoaded) new UpdateNotice(version).Show();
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

        async void CheckClick(object sender, RoutedEventArgs e)
        {
            if (restartReady)
            {
                try
                {
                    if (store.StartNewer(false)) Close();
                    else RefreshUpdates();
                }
                catch (Exception error) { CheckStatus.Text = error.Message; }
            }
            else await CheckRelease(true);
        }

        void ReleasePage(object sender, RoutedEventArgs e) => UpdateNotice.OpenRelease(null);
    }
}
