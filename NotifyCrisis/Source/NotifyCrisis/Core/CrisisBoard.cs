using System.Collections.Generic;
using RimWorld.Planet;
using Verse;

namespace NotifyCrisis.Core
{
    // One event of one kind: all the raiders on one map, all the hostile
    // animals on one map, one stationary vehicle. nc-architecture.md section 12.
    public class CrisisEvent
    {
        public string key;
        public string label;
        public readonly List<GlobalTargetInfo> targets = new List<GlobalTargetInfo>();
        // Parallel to targets; null means "describe the target generically".
        public readonly List<string> lines = new List<string>();
        // Events that did not fit in a slot, only ever set on the last slot.
        public int more;

        public void Add(GlobalTargetInfo target, string line)
        {
            targets.Add(target);
            lines.Add(line);
        }
    }

    // Gives each event a fixed slot among SlotsPerKind alert classes. An event
    // keeps its slot for as long as it lasts, so a hover or click is never
    // swapped under the player. A slot is filled lowest-free-first. When there
    // are more events than slots, the last slot also carries the overflow.
    public static class CrisisBoard
    {
        public const int SlotsPerKind = 6;

        private static readonly string[][] slotKeys = NewKeys();
        private static readonly CrisisEvent[][] slotViews = NewViews();

        private static string[][] NewKeys()
        {
            var a = new string[CrisisKinds.All.Length][];
            for (int i = 0; i < a.Length; i++) a[i] = new string[SlotsPerKind];
            return a;
        }

        private static CrisisEvent[][] NewViews()
        {
            var a = new CrisisEvent[CrisisKinds.All.Length][];
            for (int i = 0; i < a.Length; i++) a[i] = new CrisisEvent[SlotsPerKind];
            return a;
        }

        public static CrisisEvent ViewOf(CrisisKind kind, int slot)
        {
            return slotViews[(int)kind][slot];
        }

        // Called by the scan with every current event of the kind.
        public static void Assign(CrisisKind kind, List<CrisisEvent> events)
        {
            string[] keys = slotKeys[(int)kind];
            CrisisEvent[] views = slotViews[(int)kind];

            for (int s = 0; s < SlotsPerKind; s++)
            {
                views[s] = null;
                if (keys[s] != null && IndexOf(events, keys[s]) < 0)
                {
                    keys[s] = null;
                }
            }

            var overflow = new List<CrisisEvent>();
            for (int i = 0; i < events.Count; i++)
            {
                if (SlotOf(keys, events[i].key) >= 0) continue;
                int free = -1;
                for (int s = 0; s < SlotsPerKind; s++)
                {
                    if (keys[s] == null) { free = s; break; }
                }
                if (free >= 0) keys[free] = events[i].key; else overflow.Add(events[i]);
            }

            for (int s = 0; s < SlotsPerKind; s++)
            {
                if (keys[s] != null) views[s] = events[IndexOf(events, keys[s])];
            }

            // Overflow only exists when every slot is full, so the last slot has an event.
            if (overflow.Count > 0)
            {
                CrisisEvent last = views[SlotsPerKind - 1];
                var merged = new CrisisEvent { key = last.key, label = last.label, more = overflow.Count };
                merged.targets.AddRange(last.targets);
                merged.lines.AddRange(last.lines);
                for (int i = 0; i < overflow.Count; i++)
                {
                    merged.targets.AddRange(overflow[i].targets);
                    merged.lines.AddRange(overflow[i].lines);
                }
                views[SlotsPerKind - 1] = merged;
            }
        }

        private static int IndexOf(List<CrisisEvent> events, string key)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].key == key) return i;
            }
            return -1;
        }

        private static int SlotOf(string[] keys, string key)
        {
            for (int s = 0; s < keys.Length; s++)
            {
                if (keys[s] == key) return s;
            }
            return -1;
        }
    }
}
