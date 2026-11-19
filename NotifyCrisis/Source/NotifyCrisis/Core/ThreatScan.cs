using System.Collections.Generic;
using NotifyCrisis.Compat;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace NotifyCrisis.Core
{
    // One scan shared by all the alerts, at most four times a second of real
    // time. It groups what it finds into events (one per kind per map, one per
    // stationary vehicle) and hands them to CrisisBoard, which gives each a
    // stable slot.
    //
    // Vanilla facts used (lib\Assembly-CSharp.dll, 1.5.4409, read 2026-11-10):
    //   GenHostility.IsActiveThreatTo(IAttackTarget, Faction) = HostileTo the
    //     faction AND IsPotentialThreat. IsPotentialThreat is false for any
    //     prisoner, for a fleeing pawn, a dormant pawn and an unreachable one.
    //   Thing.HostileTo(Faction) is true for a pawn in a mental state that
    //     forces hostility (manhunter, berserk), a predator hunting that
    //     faction's pawn, a prison-breaking prisoner (lord job
    //     LordJob_PrisonBreak) and a rebelling slave.
    // So a prisoner is tested with HostileTo itself; everyone else with
    // IsActiveThreatTo. No fog filter: hostiles under fog count (user, 2026-11-10).
    public static class ThreatScan
    {
        private const float MinSecondsBetweenScans = 0.25f;

        private static readonly List<CrisisEvent>[] events = NewEvents();

        private static float lastScan = -100f;
        private static Game lastGame;

        private static List<CrisisEvent>[] NewEvents()
        {
            var a = new List<CrisisEvent>[CrisisKinds.All.Length];
            for (int i = 0; i < a.Length; i++) a[i] = new List<CrisisEvent>();
            return a;
        }

        public static void EnsureFresh()
        {
            if (Current.ProgramState != ProgramState.Playing || Find.Maps == null)
            {
                ClearEvents();
                Publish();
                return;
            }
            float now = Time.realtimeSinceStartup;
            if (ReferenceEquals(lastGame, Current.Game) && now - lastScan < MinSecondsBetweenScans)
            {
                return;
            }
            lastScan = now;
            lastGame = Current.Game;
            Scan();
        }

        private static void ClearEvents()
        {
            for (int i = 0; i < events.Length; i++) events[i].Clear();
        }

        private static void Publish()
        {
            foreach (CrisisKind kind in CrisisKinds.All)
            {
                CrisisBoard.Assign(kind, events[(int)kind]);
            }
        }

        private static bool IsManhunterState(MentalStateDef def)
        {
            return def != null && (def == MentalStateDefOf.Manhunter || def == MentalStateDefOf.ManhunterPermanent
                || def == MentalStateDefOf.ManhunterBloodRain);
        }

        // Insects of an infestation: Insect faction, or insectoid flesh as a backup.
        private static bool IsInsect(Pawn p)
        {
            if (p.Faction != null && p.Faction.def == FactionDefOf.Insect) return true;
            return p.RaceProps.FleshType == FleshTypeDefOf.Insectoid;
        }

        // The event of this kind on this map, made on first use in a scan.
        private static CrisisEvent EventFor(CrisisKind kind, Map map)
        {
            string key = "M" + map.uniqueID;
            List<CrisisEvent> list = events[(int)kind];
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].key == key) return list[i];
            }
            var e = new CrisisEvent { key = key, label = map.Parent != null ? map.Parent.LabelCap.ToString() : "map" };
            list.Add(e);
            return e;
        }

        private static void AddThing(CrisisKind kind, Map map, Thing thing)
        {
            EventFor(kind, map).Add(new GlobalTargetInfo(thing), null);
        }

        private static void Scan()
        {
            ClearEvents();
            Faction player = Faction.OfPlayer;
            List<Map> maps = Find.Maps;
            for (int m = 0; m < maps.Count; m++)
            {
                Map map = maps[m];
                // Maps the player is on: a home, one holding a spawned colonist,
                // or one where a colonist is aboard a spawned vehicle.
                if (!map.IsPlayerHome && !map.mapPawns.AnyColonistSpawned && !VehicleCompat.HasColonistAboardOnMap(map))
                {
                    continue;
                }

                IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn p = pawns[i];
                    if (p.Dead || p.Downed || !p.HostileTo(player))
                    {
                        continue;
                    }

                    if (p.IsPrisonerOfColony || p.IsSlaveOfColony)
                    {
                        if (!p.ThreatDisabled(null))
                        {
                            AddThing(CrisisKind.Prisoners, map, p);
                        }
                        continue;
                    }

                    if (!GenHostility.IsActiveThreatTo(p, player))
                    {
                        continue;
                    }

                    if (IsInsect(p))
                    {
                        AddThing(CrisisKind.Infestation, map, p);
                    }
                    else if (p.RaceProps.Animal)
                    {
                        AddThing(CrisisKind.Animals, map, p);
                        if (IsManhunterState(p.MentalStateDef))
                        {
                            AddThing(CrisisKind.Manhunter, map, p);
                        }
                    }
                    else
                    {
                        AddThing(CrisisKind.Raid, map, p);
                    }
                }

                // Hostile things that are not pawns (turrets and the like).
                foreach (IAttackTarget t in map.attackTargetsCache.TargetsHostileToColony)
                {
                    Thing thing = t.Thing;
                    if (thing is Pawn || thing.Destroyed)
                    {
                        continue;
                    }
                    if (GenHostility.IsActiveThreatTo(t, player))
                    {
                        AddThing(CrisisKind.Raid, map, thing);
                    }
                }
            }

            // One event per stationary vehicle, caravan or aircraft.
            for (int i = 0; i < VehicleTimers.Reached.Count; i++)
            {
                StationaryEntry e = VehicleTimers.Reached[i];
                var ev = new CrisisEvent { key = e.key, label = e.label };
                ev.Add(e.target, e.label + ": " + e.aboard + " aboard, stationary " + (int)(e.seconds / 60f) + " min, at " + e.where);
                events[(int)CrisisKind.Vehicle].Add(ev);
            }

            Publish();
        }
    }
}
