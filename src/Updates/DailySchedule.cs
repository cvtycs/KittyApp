using System;
using System.Globalization;
using System.Security.Principal;

namespace BowCursor
{
    internal static class DailySchedule
    {
        public static string Name => "KittyApp Update - " + Environment.UserName;
        public const string Argument = "--daily-check";

        // A visible interactive-user task. No password, service or elevation.
        public static void Set(UpdateStore store, bool enabled)
        {
            if (UpdateStore.Elevated) throw new InvalidOperationException("Откройте приложение без прав администратора.");
            dynamic scheduler = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
            scheduler.Connect();
            dynamic root = scheduler.GetFolder("\\");
            string legacy = "BowCursor Update - " + Environment.UserName;
            try
            {
                dynamic oldJob = root.GetTask(legacy);
                dynamic oldAction = oldJob.Definition.Actions.Item(1);
                if (oldAction.Arguments == Argument && ((string)oldAction.Path).StartsWith(
                        store.Root + "\\", StringComparison.OrdinalIgnoreCase))
                    root.DeleteTask(legacy, 0);
            }
            catch (Exception e) when (e.HResult == unchecked((int)0x80070002)) { }
            dynamic existing = null;
            try { existing = root.GetTask(Name); }
            catch (Exception e) when (e.HResult == unchecked((int)0x80070002)) { }
            if (!enabled)
            {
                if (existing != null) root.DeleteTask(Name, 0);
                return;
            }
            var exe = store.LocalRunner();
            if (existing != null && existing.Enabled && existing.Definition.Actions.Count == 1)
            {
                dynamic old = existing.Definition.Actions.Item(1);
                if (old.Path == exe && old.Arguments == Argument) return;
            }
            dynamic job = scheduler.NewTask(0);
            job.RegistrationInfo.Author = "KittyApp";
            job.RegistrationInfo.Description = "Ежедневная проверка новых версий KittyApp на GitHub. Отключается в разделе «Обновления».";
            job.Settings.StartWhenAvailable = true;
            job.Settings.DisallowStartIfOnBatteries = false;
            job.Settings.StopIfGoingOnBatteries = false;
            job.Settings.RunOnlyIfNetworkAvailable = true;
            job.Settings.ExecutionTimeLimit = "PT4M";
            job.Settings.MultipleInstances = 2;
            dynamic trigger = job.Triggers.Create(2); // TASK_TRIGGER_DAILY
            trigger.StartBoundary = DateTime.Today.AddHours(13).ToString("s", CultureInfo.InvariantCulture);
            trigger.DaysInterval = (short)1;
            dynamic action = job.Actions.Create(0);
            action.Path = exe;
            action.Arguments = Argument;
            job.Principal.RunLevel = 0;
            const int createOrUpdate = 6, interactiveToken = 3;
            using (var user = WindowsIdentity.GetCurrent())
                root.RegisterTaskDefinition(Name, job, createOrUpdate, user.User.Value, null, interactiveToken);
        }
    }
}
