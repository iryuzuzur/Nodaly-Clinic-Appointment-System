namespace Nodaly_Clinic_Appointment_System.Helpers
{
    // Attempt limit for Forgot Password
    public static class PasswordRecoveryHelper
    {
        private static readonly Dictionary<string, (int Count, DateTime Start)> Attempts = new();
        private static readonly object Gate = new();

        // Counts one attempt against every key. Returns false when any key is over the limit.
        // In memory only: the counters reset when the application restarts.
        public static bool TryAttempt(int max, TimeSpan window, out bool firstBlock, params string[] keys)
        {
            var now = DateTime.UtcNow;
            var allowed = true;
            firstBlock = false;

            lock (Gate)
            {
                foreach (var old in Attempts.Where(a => now - a.Value.Start >= window).Select(a => a.Key).ToList())
                    Attempts.Remove(old);

                foreach (var key in keys)
                {
                    var entry = Attempts.TryGetValue(key, out var found) ? found : (Count: 0, Start: now);
                    entry.Count++;
                    Attempts[key] = entry;

                    if (entry.Count > max)
                    {
                        allowed = false;
                        if (entry.Count == max + 1) firstBlock = true;
                    }
                }
            }
            return allowed;
        }
    }
}
