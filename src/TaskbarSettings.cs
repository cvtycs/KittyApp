using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace BowCursor
{
    public partial class MainWindow
    {
        DispatcherTimer taskbarTimer;
        Palette previewColor, previewIcons;

        internal async void ResumeDecorations()
        {
            try
            {
                if (companion.Elevated) return;
                await Task.Run(companion.Resume);
                if (IsVisible && !busy && !Overlay.IsVisible && companion.Options != Decorations.None)
                {
                    if (WithIcons) DisplayIconStatus();
                    var warning = LoginWarning();
                    if (warning != null) Notify(warning);
                }
            }
            catch (Exception ex) when (Companion.Transient(ex) || ex is NotSupportedException)
            {
                if (IsVisible && !busy && !Overlay.IsVisible) Notify(Strings.DecorNotStarted);
            }
        }

        string LoginWarning()
        {
            switch (companion.Permission)
            {
                case CompanionStartup.Approval.Disabled: return Strings.DecorDisabled;
                case CompanionStartup.Approval.Policy: return Strings.DecorPolicy;
                case CompanionStartup.Approval.Unknown: return Strings.DecorCheck;
                default: return null;
            }
        }

        void OpenTaskbar(object sender, RoutedEventArgs e) => ShowPanel(TaskbarPanel, Strings.Taskbar.Text);

        void BackToSettings(object sender, RoutedEventArgs e)
        {
            DisableTrim.Visibility = companion.Active == null ? Visibility.Collapsed : Visibility.Visible;
            ShowPanel(SettingsPanel, Strings.Settings);
        }

        void TaskbarVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (!(bool)e.NewValue)
            {
                taskbarTimer?.Stop();
                // The companion can also opt out from its own menu while
                // the status panel is open. Refresh the underlying hub.
                if (ready && IsVisible && !busy) DisplayStatus();
                return;
            }
            if (taskbarTimer == null)
            {
                taskbarTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
                taskbarTimer.Tick += (_, __) => { if (!busy) ShowTaskbarStatus(); };
                Closed += (_, __) => taskbarTimer.Stop();
            }
            ShowTaskbarStatus();
            taskbarTimer.Start();
        }

        static string Detail(TrimState state)
        {
            switch (state)
            {
                case TrimState.Visible: return Strings.DecorOnHint;
                case TrimState.WaitingForExplorer: return Strings.DecorWaiting;
                case TrimState.Fullscreen: return Strings.DecorFullscreen;
                case TrimState.AutoHidden: return Strings.DecorHidden;
                case TrimState.HighContrast: return Strings.DecorContrast;
                case TrimState.Retrying: return Strings.DecorRetry;
                case TrimState.Stalled: return Strings.DecorStalled;
                default: return Strings.DecorStarting;
            }
        }

        void ShowTaskbarStatus()
        {
            try
            {
                var choice = companion.Selection();
                bool enabled = (choice.Options & Decorations.Taskbar) != 0;
                var buttonColor = (choice.Options & Decorations.TaskIcons) != 0 ? choice.Icons ?? choice.Color : null;
                bool running = enabled && companion.Running;
                var state = running ? companion.State : TrimState.Idle;
                var permission = companion.Permission;
                bool allowed = permission == CompanionStartup.Approval.Allowed;
                var color = choice.Color ?? themeColor ?? icons.Active ?? desktop?.Active ?? selected;
                if (color != previewColor || previewIcons != buttonColor)
                {
                    TaskbarPreview.Source = TaskbarTrim.Preview(color, 660, 80,
                        replaceIcons: buttonColor != null, iconPalette: buttonColor);
                    previewColor = color;
                    previewIcons = buttonColor;
                }
                TaskbarPalette.Text = color.Label;
                TaskbarIconHint.Text = buttonColor == null ? Strings.OtherIconsOff : Strings.OtherIconsSelected(buttonColor.Label);
                TaskbarStatus.Text = !enabled ? (buttonColor == null ? Strings.DecorOff : Strings.PatternOff) : !running ? Strings.DecorStopped :
                    state == TrimState.Visible ? Strings.DecorOn : Strings.DecorPending;
                TaskbarHint.Text = !enabled ? Strings.DecorOffHint : running ? Detail(state) :
                    allowed ? Strings.DecorStoppedHint : "";
                TaskbarLogin.Text = companion.Elevated ? Strings.OpenAsUser :
                    !allowed ? (permission == CompanionStartup.Approval.Disabled
                        ? Strings.DecorWindows : LoginWarning()) : choice.Options != Decorations.None ? Strings.DecorLogin : Strings.CompanionStart;
                RepairTaskbar.Content = !enabled ? Strings.DecorEnable : running ? Strings.DecorRefresh : Strings.DecorRestore;
                RepairTaskbar.IsEnabled = !companion.Elevated && (allowed || choice.Color == null || running);
                RemoveTaskbar.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
                StartupSettings.Visibility = !allowed && permission != CompanionStartup.Approval.Policy
                    ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex) when (Companion.Transient(ex))
            {
                TaskbarStatus.Text = Strings.Taskbar.Text;
                RepairTaskbar.Content = Strings.DecorRestore;
                TaskbarHint.Text = ex.Message;
                TaskbarIconHint.Text = "";
                TaskbarLogin.Text = Strings.DecorCheck;
                RemoveTaskbar.Visibility = Visibility.Collapsed;
                StartupSettings.Visibility = Visibility.Visible;
                RepairTaskbar.IsEnabled = false;
            }
        }

        void OpenWindowsStartup(object sender, RoutedEventArgs e)
        {
            try { using (Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true })) { } }
            catch (Exception ex) when (Companion.Transient(ex)) { Info(Strings.ActionFailed, ex.Message); }
        }

        async void RepairTaskbarClick(object sender, RoutedEventArgs e)
        {
            if (busy || !TaskbarPanel.IsVisible) return;
            var color = previewColor;
            if (await Perform(Strings.Refreshing, () =>
            {
                var choice = companion.Selection();
                if ((choice.Options & Decorations.Taskbar) != 0 && companion.Running)
                {
                    if (!companion.RequestRefresh()) throw new IOException(Strings.DecorNotStarted);
                    return;
                }
                companion.Enable(choice.Color ?? color, choice.Options | Decorations.Taskbar, choice.Icons);
            }, null)) TaskbarChanged();
        }

        async void RemoveTaskbarClick(object sender, RoutedEventArgs e)
        {
            if (busy || !TaskbarPanel.IsVisible) return;
            if (await Perform(Strings.Disabling, () =>
            {
                var choice = companion.Selection();
                if ((choice.Options & Decorations.Taskbar) == 0) return;
                var remaining = choice.Options & ~Decorations.Taskbar;
                if (remaining == Decorations.None) companion.Disable();
                else companion.Enable(choice.Color, remaining, choice.Icons);
            }, null)) TaskbarChanged();
        }

        void TaskbarChanged()
        {
            if (section == Section.Themes && !inHub)
            {
                picked[7] = (companion.Options & Decorations.Taskbar) != 0;
                DrawParts();
            }
            ShowTaskbarStatus();
        }
    }
}
