using System.Collections.Generic;
using NotifyCrisis.Compat;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace NotifyCrisis.Core
{
    // One stationary vehicle (or vehicle caravan or aircraft) with someone aboard.
    public class StationaryEntry
    {
        public string key;
        public Thing thing;          // map vehicle, or null
        public WorldObject worldObj; // caravan or aircraft, or null
        public GlobalTargetInfo target;
        public string label;
        public string where;
        public int aboard;
        public float seconds;
    }

    // Saved stopwatch per stationary vehicle. Five real minutes, but the clock
    // only advances while the game is not paused, and the seconds are saved
    // with the game so they carry over a load (nc-architecture.md section 10
    // item 9). The sweep runs once per real second, not per frame or per tick.
    public class VehicleTimers : GameComponent
    {
        public const float ThresholdSeconds = 300f;
        private const float SweepEvery = 1f;
        // Stops shorter than this are ordinary driving and are not logged.
        private const float LogWorthySeconds = 30f;
        private const float MaxFrameSeconds = 0.25f;

        private Dictionary<string, float> seconds = new Dictionary<string, float>();

        private float sinceSweep;
        private float unpausedSince;

        // Results of the latest sweep. Read by the vehicle alert.
        public static readonly List<StationaryEntry> Stationary = new List<StationaryEntry>();
        public static readonly List<StationaryEntry> Reached = new List<StationaryEntry>();
        // Why each entry that had reached five minutes left, by entry key. The
        // alert slot that showed it reads and removes its own.
        public static readonly Dictionary<string, string> EndReasons = new Dictionary<string, string>();

        private readonly Dictionary<string, StationaryEntry> previous = new Dictionary<string, StationaryEntry>();
        private readonly Dictionary<string, StationaryEntry> current = new Dictionary<string, StationaryEntry>();
        private readonly List<string> stale = new List<string>();
        private readonly HashSet<string> startLogged = new HashSet<string>();

        public VehicleTimers(Game game)
        {
            Stationary.Clear();
            Reached.Clear();
            EndReasons.Clear();
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref seconds, "seconds", LookMode.Value, LookMode.Value);
            if (seconds == null)
            {
                seconds = new Dictionary<string, float>();
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                // Stops already past 30 s when saved were logged before the save.
                foreach (KeyValuePair<string, float> pair in seconds)
                {
                    if (pair.Value >= LogWorthySeconds)
                    {
                        startLogged.Add(pair.Key);
                    }
                }
            }
        }

        public override void GameComponentUpdate()
        {
            if (Current.ProgramState != ProgramState.Playing || Find.TickManager == null)
            {
                return;
            }

            // Capped so an autosave or hitch frame does not add its whole length.
            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds);
            sinceSweep += dt;
            if (!Find.TickManager.Paused)
            {
                unpausedSince += dt;
            }
            if (sinceSweep < SweepEvery)
            {
                return;
            }

            // While paused the sweep still runs, with zero elapsed time, so the
            // alert is rebuilt after a load even if the game starts paused.
            Sweep(unpausedSince);
            sinceSweep = 0f;
            unpausedSince = 0f;
        }

        private void Sweep(float elapsed)
        {
            if (!VehicleCompat.MapVehicles)
            {
                Stationary.Clear();
                Reached.Clear();
                return;
            }

            current.Clear();
            Faction player = Faction.OfPlayer;

            List<Map> maps = Find.Maps;
            for (int m = 0; m < maps.Count; m++)
            {
                Map map = maps[m];
                IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn v = pawns[i];
                    if (!VehicleCompat.IsVehiclePawn(v) || v.Faction != player || v.Dead)
                    {
                        continue;
                    }
                    int aboard = VehicleCompat.CountAboard(v);
                    if (aboard > 0 && VehicleCompat.IsStationaryOnMap(v))
                    {
                        string mapName = map.Parent != null ? map.Parent.LabelCap.ToString() : "map";
                        Add(new StationaryEntry
                        {
                            key = v.GetUniqueLoadID(),
                            thing = v,
                            target = new GlobalTargetInfo(v),
                            label = v.LabelShort,
                            where = mapName + " " + v.Position,
                            aboard = aboard
                        });
                    }
                }
            }

            if (VehicleCompat.CaravanVehicles)
            {
                List<Caravan> caravans = Find.WorldObjects.Caravans;
                for (int i = 0; i < caravans.Count; i++)
                {
                    Caravan c = caravans[i];
                    if (!c.IsPlayerControlled || !VehicleCompat.IsVehicleCaravan(c))
                    {
                        continue;
                    }
                    int aboard = 0;
                    List<Pawn> members = c.PawnsListForReading;
                    for (int k = 0; k < members.Count; k++)
                    {
                        if (VehicleCompat.IsVehiclePawn(members[k]))
                        {
                            aboard += VehicleCompat.CountAboard(members[k]);
                        }
                    }
                    if (aboard > 0 && VehicleCompat.IsStationaryCaravan(c))
                    {
                        Add(new StationaryEntry
                        {
                            key = c.GetUniqueLoadID(),
                            worldObj = c,
                            target = new GlobalTargetInfo(c),
                            label = c.LabelCap,
                            where = "world tile " + c.Tile,
                            aboard = aboard
                        });
                    }
                }
            }

            if (VehicleCompat.AerialVehicles)
            {
                List<WorldObject> all = Find.WorldObjects.AllWorldObjects;
                for (int i = 0; i < all.Count; i++)
                {
                    WorldObject o = all[i];
                    if (!VehicleCompat.IsAerial(o))
                    {
                        continue;
                    }
                    Pawn vehicle = VehicleCompat.AerialVehicle(o);
                    if (vehicle == null || vehicle.Faction != player)
                    {
                        continue;
                    }
                    int aboard = VehicleCompat.CountAboard(vehicle);
                    if (aboard > 0 && VehicleCompat.IsStationaryAerial(o))
                    {
                        Add(new StationaryEntry
                        {
                            key = o.GetUniqueLoadID(),
                            worldObj = o,
                            target = new GlobalTargetInfo(o),
                            label = vehicle.LabelShort + " (aircraft)",
                            where = "world tile " + o.Tile,
                            aboard = aboard
                        });
                    }
                }
            }

            Advance(elapsed);
        }

        private void Add(StationaryEntry e)
        {
            current[e.key] = e;
        }

        private void Advance(float elapsed)
        {
            // Entries that were stationary and no longer are: forget the timer.
            stale.Clear();
            foreach (string key in seconds.Keys)
            {
                if (!current.ContainsKey(key))
                {
                    stale.Add(key);
                }
            }
            if (EndReasons.Count > 50) EndReasons.Clear();
            for (int i = 0; i < stale.Count; i++)
            {
                string key = stale[i];
                float had = seconds[key];
                seconds.Remove(key);
                startLogged.Remove(key);
                StationaryEntry last;
                previous.TryGetValue(key, out last);
                string label = last != null ? last.label : key;
                string why = last != null ? WhyNotStationary(last) : "no longer tracked";
                if (had >= ThresholdSeconds)
                {
                    // One vehicle leaving the alert is its own event.
                    CrisisLog.Event("Vehicle left the stationary alert: " + label + " after " + Mathf.RoundToInt(had) + " s: " + why);
                    if (VehicleAlertEnabled())
                    {
                        EndReasons[key] = why;
                    }
                }
                if (had >= LogWorthySeconds)
                {
                    CrisisLog.Detail("Vehicle timer reset for " + label + " after " + Mathf.RoundToInt(had) + " s: " + why);
                }
            }

            Stationary.Clear();
            Reached.Clear();
            previous.Clear();
            foreach (KeyValuePair<string, StationaryEntry> pair in current)
            {
                StationaryEntry e = pair.Value;
                float before;
                seconds.TryGetValue(e.key, out before);
                float now = before + elapsed;
                seconds[e.key] = now;
                e.seconds = now;
                // Logged only once the stop has lasted 30 s; shorter stops are ordinary driving.
                if (now >= LogWorthySeconds && startLogged.Add(e.key))
                {
                    CrisisLog.Detail("Vehicle stationary for 30 s: " + e.label + " at " + e.where + ", " + e.aboard + " aboard.");
                }
                if (before < ThresholdSeconds && now >= ThresholdSeconds)
                {
                    CrisisLog.Event("Vehicle stationary for 5 minutes: " + e.label + " at " + e.where + ", " + e.aboard + " aboard.");
                }
                Stationary.Add(e);
                if (now >= ThresholdSeconds)
                {
                    Reached.Add(e);
                }
                previous[e.key] = e;
            }
        }

        // The alert slots only read EndReasons while enabled, so nothing is kept otherwise.
        private static bool VehicleAlertEnabled()
        {
            return NotifyCrisisMod.Settings == null || NotifyCrisisMod.Settings.enabled[(int)CrisisKind.Vehicle];
        }

        private static string WhyNotStationary(StationaryEntry e)
        {
            if (e.thing != null)
            {
                if (e.thing.Destroyed) return "vehicle destroyed";
                if (!e.thing.Spawned) return "vehicle left the map";
                var p = e.thing as Pawn;
                if (p != null && VehicleCompat.CountAboard(p) == 0) return "nobody aboard";
                return "vehicle started moving";
            }
            if (e.worldObj != null)
            {
                if (e.worldObj.Destroyed) return "caravan or aircraft gone";
                var c = e.worldObj as Caravan;
                if (c != null && !c.Spawned) return "caravan gone";
                return "started moving or nobody aboard";
            }
            return "gone";
        }
    }
}
