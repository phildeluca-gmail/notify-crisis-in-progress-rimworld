using System.Collections.Generic;
using System.Text;
using NotifyCrisis.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace NotifyCrisis.Alerts
{
    // Base of the slot alerts (36 leaf classes, six per kind). Derives from
    // Alert_Critical so the click, the pulse and the popup are vanilla's own,
    // then overrides Priority and BGColor so the settings can make it High
    // (yellow) instead. Each instance shows the event CrisisBoard has placed in
    // its slot, or nothing.
    //
    // Vanilla calls GetReport() from the 24-frame recalculation, from the
    // mouseover every frame and from the info pane, so the real work is done
    // at most four times a second and the result is cached. All logging
    // happens inside that refresh by comparing the culprit set with the
    // previous one - never in GetReport() itself.
    public abstract class CrisisAlert : Alert_Critical
    {
        private const float RefreshSeconds = 0.25f;
        private const float ChangeLogEverySeconds = 5f;
        private const int LabelsInLog = 8;
        private const int LinesInExplanation = 12;

        private readonly List<GlobalTargetInfo> targets = new List<GlobalTargetInfo>();
        private readonly List<GlobalTargetInfo> lastUp = new List<GlobalTargetInfo>();
        private readonly HashSet<string> keys = new HashSet<string>();
        private HashSet<string> loggedKeys = new HashSet<string>();
        private AlertReport report = AlertReport.Inactive;
        private float lastRefresh = -100f;
        private float startedAt;
        private float lastChangeLog;
        private bool wasUp;
        private int lastMessageFrame = -1;
        private int clickIndex = -1;

        protected readonly CrisisKind Kind;
        protected readonly int Slot;

        private CrisisEvent view;
        private readonly List<string> lines = new List<string>();
        // Key and label of the event shown now, or the last one shown while inactive.
        private string eventKey;
        private string eventLabel = "";

        protected CrisisAlert(CrisisKind kind, int slot)
        {
            Kind = kind;
            Slot = slot;
        }

        // "Raid slot 2 (Home)": names the event in every log line.
        private string Tag
        {
            get { return Kind + " slot " + (Slot + 1) + " (" + eventLabel + ")"; }
        }

        public override AlertPriority Priority
        {
            get
            {
                NotifyCrisisSettings s = NotifyCrisisMod.Settings;
                return s == null || s.critical[(int)Kind] ? AlertPriority.Critical : AlertPriority.High;
            }
        }

        // Vanilla's Alert_Critical pulses red. High is a yellow pulse of the same shape.
        protected override Color BGColor
        {
            get
            {
                if (Priority == AlertPriority.Critical)
                {
                    return base.BGColor;
                }
                float v = Pulser.PulseBrightness(0.5f, 0.35f);
                return new Color(v, v, v) * new Color(0.95f, 0.8f, 0.1f);
            }
        }

        // The "Critical alert: ..." popup is only for the Critical setting.
        protected override bool DoMessage => Priority == AlertPriority.Critical;

        public override string GetLabel()
        {
            string name = string.IsNullOrEmpty(eventLabel) ? "" : ": " + eventLabel;
            string more = view != null && view.more > 0 ? " +" + view.more + " more" : "";
            return CrisisKinds.LabelText(Kind) + name + more + " (" + targets.Count + ")";
        }

        public override TaggedString GetExplanation()
        {
            var sb = new StringBuilder();
            sb.AppendLine(CrisisKinds.ExplanationLead(Kind));
            sb.AppendLine();
            int shown = 0;
            for (int i = 0; i < targets.Count && shown < LinesInExplanation; i++)
            {
                if (!targets[i].IsValid)
                {
                    continue;
                }
                sb.AppendLine("  - " + (i < lines.Count && lines[i] != null ? lines[i] : Describe(targets[i])));
                shown++;
            }
            if (targets.Count > shown)
            {
                sb.AppendLine("  ... and " + (targets.Count - shown) + " more");
            }
            return sb.ToString().TrimEndNewlines();
        }

        public override AlertReport GetReport()
        {
            float now = Time.realtimeSinceStartup;
            if (now - lastRefresh >= RefreshSeconds)
            {
                lastRefresh = now;
                Refresh(now);
            }
            return report;
        }

        // Called every frame vanilla keeps the alert active. Vanilla's own
        // popup fires when the previous frame was not active; the same test
        // is repeated here only to write the log line for it.
        public override void AlertActiveUpdate()
        {
            bool popup = DoMessage && lastMessageFrame < Time.frameCount - 1;
            base.AlertActiveUpdate();
            if (popup)
            {
                CrisisLog.FileEvent("ALERT " + Tag + " popup shown: Critical alert, " + targets.Count + " culprits.");
            }
            lastMessageFrame = Time.frameCount;
        }

        // Own cycle instead of vanilla's: steps through THIS event's valid
        // targets only (the list Refresh built from this slot's CrisisEvent),
        // left click forward, right click back, and logs which one it went to.
        protected override void OnClick()
        {
            bool right = Event.current != null && Event.current.button == 1;
            var valid = new List<GlobalTargetInfo>();
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i].IsValid) valid.Add(targets[i]);
            }
            if (valid.Count == 0)
            {
                CrisisLog.FileEvent("ALERT " + Tag + " clicked (" + (right ? "right" : "left") + " button): no valid culprits, nothing to jump to.");
                return;
            }
            clickIndex += right ? -1 : 1;
            int at = GenMath.PositiveMod(clickIndex, valid.Count);
            GlobalTargetInfo go = valid[at];
            CameraJumper.TryJumpAndSelect(go);
            CrisisLog.FileEvent("ALERT " + Tag + " clicked (" + (right ? "right" : "left") + " button): jumped to " + (at + 1) + " of "
                + valid.Count + " culprits: " + Describe(go) + ".");
        }

        private void Refresh(float now)
        {
            bool enabled = NotifyCrisisMod.Settings == null || NotifyCrisisMod.Settings.enabled[(int)Kind];

            targets.Clear();
            lines.Clear();
            keys.Clear();
            view = null;
            if (enabled)
            {
                ThreatScan.EnsureFresh();
                view = CrisisBoard.ViewOf(Kind, Slot);
            }
            if (view != null)
            {
                for (int i = 0; i < view.targets.Count; i++)
                {
                    if (view.targets[i].IsValid)
                    {
                        targets.Add(view.targets[i]);
                        lines.Add(view.lines[i]);
                        keys.Add(KeyOf(view.targets[i]));
                    }
                }
            }

            bool up = targets.Count > 0;

            // The slot was handed to a different event without a gap: the old
            // event ended and a new one begins.
            if (up && wasUp && view.key != eventKey)
            {
                EndEvent(now, enabled);
                wasUp = false;
            }

            if (up && !wasUp)
            {
                eventKey = view.key;
                eventLabel = view.label;
                startedAt = now;
                lastChangeLog = now;
                loggedKeys = new HashSet<string>(keys);
                CrisisLog.FileEvent("ALERT " + Tag + " started: " + targets.Count + " culprits - " + Summary() + ". " + Labels(targets));
            }
            else if (!up && wasUp)
            {
                EndEvent(now, enabled);
            }
            else if (up && now - lastChangeLog >= ChangeLogEverySeconds && !keys.SetEquals(loggedKeys))
            {
                int added = 0, removed = 0;
                foreach (string k in keys) if (!loggedKeys.Contains(k)) added++;
                foreach (string k in loggedKeys) if (!keys.Contains(k)) removed++;
                CrisisLog.FileDetail("ALERT " + Tag + " changed: " + targets.Count + " culprits now (+" + added + " -" + removed + ").");
                loggedKeys = new HashSet<string>(keys);
                lastChangeLog = now;
            }
            wasUp = up;
            if (up)
            {
                lastUp.Clear();
                lastUp.AddRange(targets);
            }

            report = up ? AlertReport.CulpritsAre(targets) : AlertReport.Inactive;
        }

        private void EndEvent(float now, bool enabled)
        {
            string reason = !enabled ? "alert switched off in settings" : (SpecificEndReason() ?? GenericEndReason());
            CrisisLog.FileEvent("ALERT " + Tag + " ended after " + Mathf.RoundToInt(now - startedAt) + " s (" + reason + ").");
            loggedKeys.Clear();
        }

        // A vehicle's own reason, recorded by VehicleTimers when it left the alert.
        private string SpecificEndReason()
        {
            string why;
            if (Kind == CrisisKind.Vehicle && eventKey != null && VehicleTimers.EndReasons.TryGetValue(eventKey, out why))
            {
                VehicleTimers.EndReasons.Remove(eventKey);
                return why;
            }
            return null;
        }

        private static string KeyOf(GlobalTargetInfo t)
        {
            if (t.HasThing) return "T" + t.Thing.thingIDNumber;
            if (t.HasWorldObject) return "W" + t.WorldObject.ID;
            return "X" + t.ToString();
        }

        protected static string Describe(GlobalTargetInfo t)
        {
            if (t.HasThing)
            {
                Thing thing = t.Thing;
                string where = thing.Map != null && thing.Map.Parent != null ? thing.Map.Parent.LabelCap.ToString() : "map";
                return thing.LabelShortCap + " (" + where + " " + thing.Position + ")";
            }
            if (t.HasWorldObject)
            {
                return t.WorldObject.LabelCap + " (world tile " + t.WorldObject.Tile + ")";
            }
            return t.ToString();
        }

        private static string Labels(List<GlobalTargetInfo> list)
        {
            var sb = new StringBuilder();
            int n = Mathf.Min(list.Count, LabelsInLog);
            for (int i = 0; i < n; i++)
            {
                if (i > 0) sb.Append("; ");
                sb.Append(Describe(list[i]));
            }
            if (list.Count > n) sb.Append("; and " + (list.Count - n) + " more");
            return sb.ToString();
        }

        // Label may be null on a modded def; fall back to defName, never null.
        private static string NameOf(Def def)
        {
            if (def == null) return "?";
            return !string.IsNullOrEmpty(def.label) ? def.label : (def.defName ?? "?");
        }

        private static string KindName(PawnKindDef kind)
        {
            return NameOf(kind);
        }

        // "3 x Pirate, 2 x Rat" by def label, top three.
        private string Summary()
        {
            var counts = new Dictionary<string, int>();
            for (int i = 0; i < targets.Count; i++)
            {
                string name = targets[i].HasThing ? (targets[i].Thing is Pawn p ? KindName(p.kindDef) : NameOf(targets[i].Thing.def))
                    : targets[i].HasWorldObject ? NameOf(targets[i].WorldObject.def) : "?";
                int c;
                counts.TryGetValue(name, out c);
                counts[name] = c + 1;
            }
            var parts = new List<KeyValuePair<string, int>>(counts);
            parts.Sort((a, b) => b.Value.CompareTo(a.Value));
            var sb = new StringBuilder();
            for (int i = 0; i < parts.Count && i < 3; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(parts[i].Value + " x " + parts[i].Key);
            }
            if (parts.Count > 3) sb.Append(", other kinds " + (parts.Count - 3));
            return sb.ToString();
        }

        // Why the culprits are gone, read from the list kept at the last refresh that had any.
        private string GenericEndReason()
        {
            int dead = 0, gone = 0, downed = 0, other = 0;
            for (int i = 0; i < lastUp.Count; i++)
            {
                GlobalTargetInfo t = lastUp[i];
                if (t.HasThing)
                {
                    Thing thing = t.Thing;
                    var p = thing as Pawn;
                    if (p != null && p.Dead) dead++;
                    else if (thing.Destroyed) gone++;
                    else if (!thing.Spawned) gone++;
                    else if (p != null && p.Downed) downed++;
                    else other++;
                }
                else if (t.HasWorldObject)
                {
                    if (t.WorldObject.Destroyed) gone++; else other++;
                }
                else
                {
                    gone++;
                }
            }
            var parts = new List<string>();
            if (dead > 0) parts.Add(dead + " dead");
            if (downed > 0) parts.Add(downed + " downed");
            if (gone > 0) parts.Add(gone + " left the map or were destroyed");
            if (other > 0) parts.Add(other + " no longer hostile or active");
            return parts.Count == 0 ? "culprits no longer valid" : string.Join(", ", parts.ToArray());
        }
    }
}
