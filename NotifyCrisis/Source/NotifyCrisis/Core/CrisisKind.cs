namespace NotifyCrisis.Core
{
    // One value per alert. The order is the order in the settings window.
    public enum CrisisKind
    {
        Raid = 0,
        Animals = 1,
        Prisoners = 2,
        Manhunter = 3,
        Vehicle = 4,
        Infestation = 5
    }

    public static class CrisisKinds
    {
        public static readonly CrisisKind[] All =
        {
            CrisisKind.Raid, CrisisKind.Animals, CrisisKind.Prisoners, CrisisKind.Manhunter, CrisisKind.Vehicle,
            CrisisKind.Infestation
        };

        public static string SettingsLabel(CrisisKind kind)
        {
            switch (kind)
            {
                case CrisisKind.Raid: return "Raid (any active hostile threat)";
                case CrisisKind.Animals: return "Hostile animals";
                case CrisisKind.Prisoners: return "Prisoners rebelling";
                case CrisisKind.Manhunter: return "Manhunters";
                case CrisisKind.Infestation: return "Infestation (hostile insects)";
                default: return "Stationary vehicle (5 real minutes)";
            }
        }

        // Start of the alert label; the map or vehicle name follows it.
        public static string LabelText(CrisisKind kind)
        {
            switch (kind)
            {
                case CrisisKind.Raid: return "Under attack";
                case CrisisKind.Animals: return "Hostile animals";
                case CrisisKind.Prisoners: return "Prisoners rebelling";
                case CrisisKind.Manhunter: return "Manhunters";
                case CrisisKind.Infestation: return "Infestation";
                default: return "Stationary vehicle";
            }
        }

        public static string ExplanationLead(CrisisKind kind)
        {
            switch (kind)
            {
                case CrisisKind.Raid: return "Hostile threats are active on this map, where you have a home or colonists. This stays up until none are left.";
                case CrisisKind.Animals: return "Animals hostile to the colony are active on this map.";
                case CrisisKind.Prisoners: return "Prisoners or slaves of the colony are hostile (prison break, berserk or rebellion).";
                case CrisisKind.Manhunter: return "Animals are in a manhunter state on this map.";
                case CrisisKind.Infestation: return "Hostile insects from an infestation are active on this map.";
                default: return "This vehicle has had people aboard (pilot, passenger or cargo) and has not moved for 5 real minutes.";
            }
        }
    }
}
