using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Threading;

namespace BowCursor
{
    // One small, session-local status record per profile. No files, window
    // titles, app names, or history. It disappears when the companion exits.
    internal enum TrimState
    {
        Starting, WaitingForExplorer, Visible, Fullscreen, AutoHidden, HighContrast, Retrying, Idle, Stalled
    }

    internal sealed class CompanionSession : IDisposable
    {
        readonly MemoryMappedFile map;
        readonly MemoryMappedViewAccessor view;
        readonly EventWaitHandle refresh;
        const int Capacity = 8;

        internal CompanionSession(string instance)
        {
            try
            {
                map = MemoryMappedFile.CreateOrOpen(instance + ".Status", Capacity);
                view = map.CreateViewAccessor(0, Capacity);
                refresh = new EventWaitHandle(false, EventResetMode.AutoReset, instance + ".Refresh");
                Publish(TrimState.Starting);
            }
            catch (Exception ex) when (Unavailable(ex))
            {
                // Optional diagnostics must never prevent decoration at login.
                Dispose();
                map = null;
                view = null;
                refresh = null;
            }
        }

        static bool Unavailable(Exception ex) => ex is IOException || ex is UnauthorizedAccessException ||
            ex is System.Security.SecurityException || ex is WaitHandleCannotBeOpenedException ||
            ex is ArgumentException || ex is NotSupportedException;

        internal bool RefreshRequested => refresh?.WaitOne(0) == true;
        internal static bool RequestRefresh(string instance)
        {
            try
            {
                if (!EventWaitHandle.TryOpenExisting(instance + ".Refresh", out var handle)) return false;
                using (handle) return handle.Set();
            }
            catch (Exception ex) when (Unavailable(ex)) { return false; }
        }

        internal void Publish(TrimState state)
        {
            if (view == null) return;
            view.Write(0, (int)state);
            view.Write(4, Environment.TickCount);
        }

        internal static TrimState Read(string instance)
        {
            try
            {
                using (var file = MemoryMappedFile.OpenExisting(instance + ".Status", MemoryMappedFileRights.Read))
                using (var reader = file.CreateViewAccessor(0, Capacity, MemoryMappedFileAccess.Read))
                {
                    var state = (TrimState)reader.ReadInt32(0);
                    var age = unchecked((uint)(Environment.TickCount - reader.ReadInt32(4)));
                    if (age > 6000) return TrimState.Stalled;
                    return Enum.IsDefined(typeof(TrimState), state) ? state : TrimState.Starting;
                }
            }
            catch (Exception ex) when (Unavailable(ex)) { return TrimState.Starting; }
        }

        public void Dispose()
        {
            refresh?.Dispose();
            view?.Dispose();
            map?.Dispose();
        }
    }
}
