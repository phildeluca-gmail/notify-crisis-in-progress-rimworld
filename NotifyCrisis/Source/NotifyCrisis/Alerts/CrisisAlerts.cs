using NotifyCrisis.Core;

namespace NotifyCrisis.Alerts
{
    // The leaf alerts: six slots for each of the six kinds. Vanilla's
    // AlertsReadout instantiates every leaf subclass of Alert with a public
    // parameterless constructor, one instance each, so a fixed pool of slot
    // classes is how one kind can show one entry per event
    // (nc-architecture.md section 12). No Harmony patch registers them.
    // Slot N shows whichever event CrisisBoard has placed in slot N; an unused
    // slot reports inactive and takes no room in the readout.

    public class Alert_CrisisRaid1 : CrisisAlert { public Alert_CrisisRaid1() : base(CrisisKind.Raid, 0) { } }
    public class Alert_CrisisRaid2 : CrisisAlert { public Alert_CrisisRaid2() : base(CrisisKind.Raid, 1) { } }
    public class Alert_CrisisRaid3 : CrisisAlert { public Alert_CrisisRaid3() : base(CrisisKind.Raid, 2) { } }
    public class Alert_CrisisRaid4 : CrisisAlert { public Alert_CrisisRaid4() : base(CrisisKind.Raid, 3) { } }
    public class Alert_CrisisRaid5 : CrisisAlert { public Alert_CrisisRaid5() : base(CrisisKind.Raid, 4) { } }
    public class Alert_CrisisRaid6 : CrisisAlert { public Alert_CrisisRaid6() : base(CrisisKind.Raid, 5) { } }

    public class Alert_CrisisAnimals1 : CrisisAlert { public Alert_CrisisAnimals1() : base(CrisisKind.Animals, 0) { } }
    public class Alert_CrisisAnimals2 : CrisisAlert { public Alert_CrisisAnimals2() : base(CrisisKind.Animals, 1) { } }
    public class Alert_CrisisAnimals3 : CrisisAlert { public Alert_CrisisAnimals3() : base(CrisisKind.Animals, 2) { } }
    public class Alert_CrisisAnimals4 : CrisisAlert { public Alert_CrisisAnimals4() : base(CrisisKind.Animals, 3) { } }
    public class Alert_CrisisAnimals5 : CrisisAlert { public Alert_CrisisAnimals5() : base(CrisisKind.Animals, 4) { } }
    public class Alert_CrisisAnimals6 : CrisisAlert { public Alert_CrisisAnimals6() : base(CrisisKind.Animals, 5) { } }

    public class Alert_CrisisPrisoners1 : CrisisAlert { public Alert_CrisisPrisoners1() : base(CrisisKind.Prisoners, 0) { } }
    public class Alert_CrisisPrisoners2 : CrisisAlert { public Alert_CrisisPrisoners2() : base(CrisisKind.Prisoners, 1) { } }
    public class Alert_CrisisPrisoners3 : CrisisAlert { public Alert_CrisisPrisoners3() : base(CrisisKind.Prisoners, 2) { } }
    public class Alert_CrisisPrisoners4 : CrisisAlert { public Alert_CrisisPrisoners4() : base(CrisisKind.Prisoners, 3) { } }
    public class Alert_CrisisPrisoners5 : CrisisAlert { public Alert_CrisisPrisoners5() : base(CrisisKind.Prisoners, 4) { } }
    public class Alert_CrisisPrisoners6 : CrisisAlert { public Alert_CrisisPrisoners6() : base(CrisisKind.Prisoners, 5) { } }

    public class Alert_CrisisManhunter1 : CrisisAlert { public Alert_CrisisManhunter1() : base(CrisisKind.Manhunter, 0) { } }
    public class Alert_CrisisManhunter2 : CrisisAlert { public Alert_CrisisManhunter2() : base(CrisisKind.Manhunter, 1) { } }
    public class Alert_CrisisManhunter3 : CrisisAlert { public Alert_CrisisManhunter3() : base(CrisisKind.Manhunter, 2) { } }
    public class Alert_CrisisManhunter4 : CrisisAlert { public Alert_CrisisManhunter4() : base(CrisisKind.Manhunter, 3) { } }
    public class Alert_CrisisManhunter5 : CrisisAlert { public Alert_CrisisManhunter5() : base(CrisisKind.Manhunter, 4) { } }
    public class Alert_CrisisManhunter6 : CrisisAlert { public Alert_CrisisManhunter6() : base(CrisisKind.Manhunter, 5) { } }

    public class Alert_CrisisVehicle1 : CrisisAlert { public Alert_CrisisVehicle1() : base(CrisisKind.Vehicle, 0) { } }
    public class Alert_CrisisVehicle2 : CrisisAlert { public Alert_CrisisVehicle2() : base(CrisisKind.Vehicle, 1) { } }
    public class Alert_CrisisVehicle3 : CrisisAlert { public Alert_CrisisVehicle3() : base(CrisisKind.Vehicle, 2) { } }
    public class Alert_CrisisVehicle4 : CrisisAlert { public Alert_CrisisVehicle4() : base(CrisisKind.Vehicle, 3) { } }
    public class Alert_CrisisVehicle5 : CrisisAlert { public Alert_CrisisVehicle5() : base(CrisisKind.Vehicle, 4) { } }
    public class Alert_CrisisVehicle6 : CrisisAlert { public Alert_CrisisVehicle6() : base(CrisisKind.Vehicle, 5) { } }

    public class Alert_CrisisInfestation1 : CrisisAlert { public Alert_CrisisInfestation1() : base(CrisisKind.Infestation, 0) { } }
    public class Alert_CrisisInfestation2 : CrisisAlert { public Alert_CrisisInfestation2() : base(CrisisKind.Infestation, 1) { } }
    public class Alert_CrisisInfestation3 : CrisisAlert { public Alert_CrisisInfestation3() : base(CrisisKind.Infestation, 2) { } }
    public class Alert_CrisisInfestation4 : CrisisAlert { public Alert_CrisisInfestation4() : base(CrisisKind.Infestation, 3) { } }
    public class Alert_CrisisInfestation5 : CrisisAlert { public Alert_CrisisInfestation5() : base(CrisisKind.Infestation, 4) { } }
    public class Alert_CrisisInfestation6 : CrisisAlert { public Alert_CrisisInfestation6() : base(CrisisKind.Infestation, 5) { } }
}
