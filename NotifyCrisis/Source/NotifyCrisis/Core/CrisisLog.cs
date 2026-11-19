using Verse;

namespace NotifyCrisis.Core
{
    // Log tag [NotifyCrisis]. Event() always writes: it is for the events the
    // mod creates (an alert starting or ending, a popup, a click, a vehicle
    // timer reaching five minutes) and each is written once per event, never
    // per frame or per recalculation. Detail() is the optional intermediate
    // layer and only writes when the verbose setting is on.
    public static class CrisisLog
    {
        public static bool VerboseLogging = true;

        private const string Prefix = "[NotifyCrisis] ";

        public static void Event(string text)
        {
            Log.Message(Prefix + text);
        }

        public static void Detail(string text)
        {
            if (VerboseLogging)
            {
                Log.Message(Prefix + text);
            }
        }

        public static void Warn(string text)
        {
            Log.Warning(Prefix + text);
        }
    }
}
