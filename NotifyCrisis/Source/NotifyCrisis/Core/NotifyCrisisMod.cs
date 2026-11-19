using UnityEngine;
using Verse;

namespace NotifyCrisis.Core
{
    // Entry point and settings host. No Harmony: the alerts are found by
    // vanilla's AlertsReadout, which instantiates every leaf subclass of Alert.
    public class NotifyCrisisMod : Mod
    {
        public static NotifyCrisisSettings Settings;

        public NotifyCrisisMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<NotifyCrisisSettings>();
            CrisisLog.VerboseLogging = Settings.verboseLogging;
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Settings.DoWindowContents(inRect);
        }

        // Must match About.xml <name>; the Mod options list is drawn from this.
        public override string SettingsCategory()
        {
            return "Ketjak's Notify Crisis";
        }
    }

    // Runs once after every mod's assemblies are loaded, so Vehicle Framework
    // can be looked up. Writes the one startup line.
    [StaticConstructorOnStartup]
    public static class Startup
    {
        static Startup()
        {
            Compat.VehicleCompat.Resolve();
        }
    }
}
