using UnityEngine;
using Verse;

namespace NotifyCrisis.Core
{
    // Per alert: switched on or off, and Critical (red, pulsing, with the
    // "Critical alert" popup) or High (yellow, no popup). nc-architecture.md
    // section 10 item 8.
    public class NotifyCrisisSettings : ModSettings
    {
        public bool verboseLogging = true;
        public bool[] enabled = { true, true, true, true, true, true };
        public bool[] critical = { true, true, true, true, true, true };

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref verboseLogging, "verboseLogging", true);
            foreach (CrisisKind kind in CrisisKinds.All)
            {
                int i = (int)kind;
                Scribe_Values.Look(ref enabled[i], "enabled_" + kind, true);
                Scribe_Values.Look(ref critical[i], "critical_" + kind, true);
            }
            CrisisLog.VerboseLogging = verboseLogging;
        }

        public void DoWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);

            foreach (CrisisKind kind in CrisisKinds.All)
            {
                int i = (int)kind;
                bool wasEnabled = enabled[i];
                listing.CheckboxLabeled(CrisisKinds.SettingsLabel(kind), ref enabled[i]);
                if (wasEnabled != enabled[i])
                {
                    CrisisLog.Event("Setting changed: " + kind + " alert " + (enabled[i] ? "switched on" : "switched off"));
                }

                if (enabled[i])
                {
                    string colour = critical[i] ? "Red (Critical)" : "Yellow (High)";
                    if (listing.ButtonText("    Colour: " + colour + "  (click to change)"))
                    {
                        critical[i] = !critical[i];
                        CrisisLog.Event("Setting changed: " + kind + " alert now " + (critical[i] ? "Critical (red)" : "High (yellow)"));
                    }
                }
                listing.Gap(6f);
            }

            bool wasVerbose = verboseLogging;
            listing.CheckboxLabeled("Verbose logging", ref verboseLogging,
                "Writes the intermediate [NotifyCrisis] lines. Alert start and end lines are always written.");
            CrisisLog.VerboseLogging = verboseLogging;
            if (wasVerbose != verboseLogging)
            {
                CrisisLog.Event("Setting changed: verbose logging " + (verboseLogging ? "on" : "off"));
            }

            listing.End();
        }
    }
}
