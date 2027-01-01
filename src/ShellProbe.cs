using System.Threading.Tasks;

namespace BowCursor
{
    // A shell call may still be blocked after its result has expired. Let a
    // fresh query through without waiting on the UI thread. Keep at most one
    // such call in reserve, even if the provider remains unavailable.
    internal static class ShellProbe
    {
        internal static bool Retire<T>(ref Task<T> current, ref Task slow, long now, long deadline)
        {
            if (slow != null && slow.IsCompleted)
            {
                _ = slow.Exception;
                slow = null;
            }
            if (current == null || current.IsCompleted || now <= deadline || slow != null) return false;
            slow = current;
            current = null;
            return true;
        }
    }
}
