using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NotifyCrisis.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace NotifyCrisis.Compat
{
    // Vehicle Framework (packageId SmashPhil.VehicleFramework) reached by
    // reflection only. Its DLL is not in lib\ and nothing here names a VF type
    // at compile time. Member names read from the 1.5 branch of Vehicles.dll
    // (modVersion 1.6.2144) on 2026-11-10, nc-architecture.md section 5 and 10.
    // Each of the three vehicle kinds resolves on its own; a missing member
    // disables only that kind and is logged once.
    public static class VehicleCompat
    {
        private static bool resolved;

        public static bool MapVehicles;
        public static bool CaravanVehicles;
        public static bool AerialVehicles;

        private static Type vehiclePawnType;
        private static Type vehicleCaravanType;
        private static Type aerialType;

        private static FieldInfo pawnPatherField;       // VehiclePawn.vehiclePather (Vehicle_PathFollower)
        private static PropertyInfo pawnPatherMoving;   // Vehicle_PathFollower.Moving
        private static PropertyInfo pawnPatherWaiting;  // Vehicle_PathFollower.Waiting (optional)
        private static PropertyInfo aboardProp;         // VehiclePawn.AllPawnsAboard
        private static FieldInfo caravanPatherField;    // VehicleCaravan.vehiclePather
        private static PropertyInfo caravanPatherMoving;     // VehicleCaravan_PathFollower.MovingNow
        private static PropertyInfo caravanPatherMovingRaw;  // VehicleCaravan_PathFollower.Moving (true even when paused)
        private static PropertyInfo caravanPatherPaused;     // VehicleCaravan_PathFollower.Paused
        private static PropertyInfo caravanOutOfFuel;        // VehicleCaravan.OutOfFuel
        private static FieldInfo aerialVehicleField;    // AerialVehicleInFlight.vehicle
        private static FieldInfo aerialFlightPathField; // AerialVehicleInFlight.flightPath (protected internal)
        private static PropertyInfo flightCircling;     // FlightPath.Circling
        private static PropertyInfo flightEmpty;        // FlightPath.Empty

        // Each failing call site warns once, not on every one-second sweep.
        private static bool warnedCountAboard, warnedHasColonist, warnedMapStationary, warnedCaravanStationary, warnedAerialStationary;

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        // Called once from the startup hook, after every mod assembly is loaded.
        public static void Resolve()
        {
            if (resolved)
            {
                return;
            }
            resolved = true;

            Assembly vf = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Vehicles");
            if (vf == null)
            {
                CrisisLog.Event("Loaded. Vehicle Framework not loaded - the stationary vehicle alert will never report.");
                return;
            }

            var missing = new System.Collections.Generic.List<string>();

            vehiclePawnType = vf.GetType("Vehicles.VehiclePawn");
            vehicleCaravanType = vf.GetType("Vehicles.VehicleCaravan");
            aerialType = vf.GetType("Vehicles.AerialVehicleInFlight");

            aboardProp = vehiclePawnType?.GetProperty("AllPawnsAboard", Any);
            pawnPatherField = vehiclePawnType?.GetField("vehiclePather", Any);
            Type pawnPather = pawnPatherField?.FieldType;
            pawnPatherMoving = pawnPather?.GetProperty("Moving", Any);
            pawnPatherWaiting = pawnPather?.GetProperty("Waiting", Any);

            caravanPatherField = vehicleCaravanType?.GetField("vehiclePather", Any);
            // MovingNow, not Moving: Moving stays true when paused, out of fuel or unable to move.
            caravanPatherMoving = caravanPatherField?.FieldType.GetProperty("MovingNow", Any);
            caravanPatherMovingRaw = caravanPatherField?.FieldType.GetProperty("Moving", Any);
            caravanPatherPaused = caravanPatherField?.FieldType.GetProperty("Paused", Any);
            caravanOutOfFuel = vehicleCaravanType?.GetProperty("OutOfFuel", Any);

            aerialVehicleField = aerialType?.GetField("vehicle", Any);
            aerialFlightPathField = aerialType?.GetField("flightPath", Any);
            Type flightPath = aerialFlightPathField?.FieldType;
            flightCircling = flightPath?.GetProperty("Circling", Any);
            flightEmpty = flightPath?.GetProperty("Empty", Any);

            MapVehicles = vehiclePawnType != null && aboardProp != null && pawnPatherField != null && pawnPatherMoving != null;
            CaravanVehicles = MapVehicles && vehicleCaravanType != null && caravanPatherField != null && caravanPatherMoving != null
                && caravanPatherMovingRaw != null && caravanPatherPaused != null && caravanOutOfFuel != null;
            AerialVehicles = MapVehicles && aerialType != null && aerialVehicleField != null && aerialFlightPathField != null
                && flightCircling != null && flightEmpty != null;

            if (!MapVehicles)
            {
                missing.Add("map vehicles (VehiclePawn" + (aboardProp == null ? ".AllPawnsAboard" : "") + (pawnPatherField == null ? ".vehiclePather" : "") + (pawnPatherMoving == null ? " Moving" : "") + ")");
            }
            if (!CaravanVehicles)
            {
                missing.Add("vehicle caravans");
            }
            if (!AerialVehicles)
            {
                missing.Add("aircraft");
            }
            if (pawnPatherWaiting == null)
            {
                missing.Add("Vehicle_PathFollower.Waiting (optional, ignored)");
            }

            CrisisLog.Event("Loaded. Vehicle Framework found. Map vehicles " + OnOff(MapVehicles) + ", vehicle caravans " + OnOff(CaravanVehicles)
                + ", aircraft " + OnOff(AerialVehicles) + (missing.Count > 0 ? ". Not resolved: " + string.Join("; ", missing.ToArray()) : "") + ".");
        }

        private static string OnOff(bool b)
        {
            return b ? "on" : "off";
        }

        public static bool IsVehiclePawn(Thing t)
        {
            return vehiclePawnType != null && vehiclePawnType.IsInstanceOfType(t);
        }

        public static bool IsVehicleCaravan(WorldObject o)
        {
            return CaravanVehicles && vehicleCaravanType.IsInstanceOfType(o);
        }

        public static bool IsAerial(WorldObject o)
        {
            return AerialVehicles && aerialType.IsInstanceOfType(o);
        }

        // Living pawns aboard: pilots and passengers (AllPawnsAboard) plus pawns
        // held as cargo, which Vehicle Framework keeps as Pawn things in the
        // vehicle's own inventory.innerContainer (VehiclePawn.cs, spawn code
        // removes them from the world pawn list the same way).
        public static int CountAboard(Pawn vehicle)
        {
            int count = 0;
            try
            {
                var aboard = aboardProp.GetValue(vehicle, null) as IEnumerable;
                if (aboard != null)
                {
                    foreach (object o in aboard)
                    {
                        var p = o as Pawn;
                        if (p != null && !p.Dead)
                        {
                            count++;
                        }
                    }
                }
                var held = vehicle.inventory?.innerContainer;
                if (held != null)
                {
                    for (int i = 0; i < held.Count; i++)
                    {
                        var p = held[i] as Pawn;
                        if (p != null && !p.Dead)
                        {
                            count++;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (!warnedCountAboard)
                {
                    warnedCountAboard = true;
                    CrisisLog.Warn("CountAboard failed, treating as nobody aboard: " + e.GetType().Name + " " + e.Message);
                }
                return 0;
            }
            return count;
        }

        // True when a colonist is aboard (pilot, passenger or cargo) a spawned
        // player vehicle on this map. Lets a temporary map where everyone is
        // inside vehicles still count as a map the player is on.
        public static bool HasColonistAboardOnMap(Map map)
        {
            if (!MapVehicles)
            {
                return false;
            }
            try
            {
                Faction player = Faction.OfPlayer;
                IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn v = pawns[i];
                    if (v.Faction != player || !IsVehiclePawn(v))
                    {
                        continue;
                    }
                    var aboard = aboardProp.GetValue(v, null) as IEnumerable;
                    if (aboard != null)
                    {
                        foreach (object o in aboard)
                        {
                            var p = o as Pawn;
                            if (p != null && !p.Dead && p.IsColonist)
                            {
                                return true;
                            }
                        }
                    }
                    var held = v.inventory?.innerContainer;
                    if (held != null)
                    {
                        for (int k = 0; k < held.Count; k++)
                        {
                            var p = held[k] as Pawn;
                            if (p != null && !p.Dead && p.IsColonist)
                            {
                                return true;
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (!warnedHasColonist)
                {
                    warnedHasColonist = true;
                    CrisisLog.Warn("HasColonistAboardOnMap failed, treating as none: " + e.GetType().Name + " " + e.Message);
                }
            }
            return false;
        }

        // A vehicle on a map is stationary when its path follower is neither
        // moving nor waiting to move.
        public static bool IsStationaryOnMap(Pawn vehicle)
        {
            try
            {
                object pather = pawnPatherField.GetValue(vehicle);
                if (pather == null)
                {
                    return false;
                }
                if ((bool)pawnPatherMoving.GetValue(pather, null))
                {
                    return false;
                }
                if (pawnPatherWaiting != null && (bool)pawnPatherWaiting.GetValue(pather, null))
                {
                    return false;
                }
                return true;
            }
            catch (Exception e)
            {
                if (!warnedMapStationary)
                {
                    warnedMapStationary = true;
                    CrisisLog.Warn("IsStationaryOnMap failed, treating as moving: " + e.GetType().Name + " " + e.Message);
                }
                return false;
            }
        }

        // A vehicle caravan is stationary when its own path follower is not
        // actually moving now (paused, out of fuel and unable to move count).
        // Night rest excuses it only when it would otherwise be travelling:
        // Vehicle Framework makes NightResting true 22:00-06:00 for any vehicle
        // caravan that is not moving, so a stranded one must not be excused.
        public static bool IsStationaryCaravan(Caravan caravan)
        {
            try
            {
                object pather = caravanPatherField.GetValue(caravan);
                if (pather == null || (bool)caravanPatherMoving.GetValue(pather, null))
                {
                    return false;
                }
                bool wouldBeMoving = (bool)caravanPatherMovingRaw.GetValue(pather, null)
                    && !(bool)caravanPatherPaused.GetValue(pather, null)
                    && !(bool)caravanOutOfFuel.GetValue(caravan, null);
                if (caravan.NightResting && wouldBeMoving)
                {
                    return false;
                }
                return true;
            }
            catch (Exception e)
            {
                if (!warnedCaravanStationary)
                {
                    warnedCaravanStationary = true;
                    CrisisLog.Warn("IsStationaryCaravan failed, treating as moving: " + e.GetType().Name + " " + e.Message);
                }
                return false;
            }
        }

        // An aircraft in flight counts as stationary when it has no flight path
        // left or is circling a tile.
        public static bool IsStationaryAerial(WorldObject aerial)
        {
            try
            {
                object path = aerialFlightPathField.GetValue(aerial);
                if (path == null)
                {
                    return true;
                }
                return (bool)flightEmpty.GetValue(path, null) || (bool)flightCircling.GetValue(path, null);
            }
            catch (Exception e)
            {
                if (!warnedAerialStationary)
                {
                    warnedAerialStationary = true;
                    CrisisLog.Warn("IsStationaryAerial failed, treating as moving: " + e.GetType().Name + " " + e.Message);
                }
                return false;
            }
        }

        public static Pawn AerialVehicle(WorldObject aerial)
        {
            try
            {
                return aerialVehicleField.GetValue(aerial) as Pawn;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
