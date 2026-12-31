using System;
using System.Globalization;
using System.IO;
using System.Security.Principal;

namespace BowCursor
{
    internal static class DailySchedule
    {
        public static string Name => "KittyApp Update - " + Environment.UserName;
        public const string Argument = "--daily-check";

        // A task name alone does not establish ownership. Validate the single
        // executable action before changing or removing an existing job.
        internal static bool OwnsAction(UpdateStore store, string path, string arguments, bool legacy)
        {
            if (arguments != Argument || string.IsNullOrEmpty(path) ||
                !path.StartsWith(store.Root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return false;
            string tail = path.Substring(store.Root.Length + 1);
            int split = tail.IndexOf(Path.DirectorySeparatorChar);
            if (split <= 0 || !Releases.ValidVersion(tail.Substring(0, split), out var version)) return false;
            string expected = legacy ? Path.Combine(store.Root, version.ToString(3), "BowCursor.exe") : store.AppPath(version);
            return string.Equals(path, expected, StringComparison.OrdinalIgnoreCase);
        }

        static bool Owned(UpdateStore store, dynamic task, bool legacy)
        {
            dynamic actions = task.Definition.Actions;
            if (actions.Count != 1) return false;
            dynamic action = actions.Item(1);
            return action.Type == 0 && OwnsAction(store, (string)action.Path, (string)action.Arguments, legacy);
        }

        // A visible interactive-user task. No password, service or elevation.
        public static void Set(UpdateStore store, bool enabled, bool userChoice = false)
        {
            if (UpdateStore.Elevated) throw new InvalidOperationException(Strings.OpenAsUser);
            dynamic scheduler = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
            scheduler.Connect();
            dynamic root = scheduler.GetFolder("\\");
            string legacy = "BowCursor Update - " + Environment.UserName;
            try
            {
                dynamic oldJob = root.GetTask(legacy);
                if (Owned(store, oldJob, true)) root.DeleteTask(legacy, 0);
            }
            catch (Exception e) when (e.HResult == unchecked((int)0x80070002)) { }
            dynamic existing = null;
            try { existing = root.GetTask(Name); }
            catch (Exception e) when (e.HResult == unchecked((int)0x80070002)) { }
            if (existing != null && !Owned(store, existing, false))
            {
                if (enabled) throw new InvalidOperationException(Strings.ScheduleConflict);
                return;
            }
            if (!enabled)
            {
                if (existing != null) root.DeleteTask(Name, 0);
                return;
            }
            var exe = store.LocalRunner();
            if (existing != null && !existing.Enabled && !userChoice)
                throw new InvalidOperationException(Strings.ScheduleDisabled);
            if (existing != null && existing.Enabled)
            {
                dynamic old = existing.Definition.Actions.Item(1);
                if (old.Path == exe && old.Arguments == Argument) return;
            }
            dynamic job = scheduler.NewTask(0);
            job.RegistrationInfo.Author = "KittyApp";
            job.RegistrationInfo.Description = Strings.DailyTask;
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
