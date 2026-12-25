using System;

namespace Errlings.Sim
{
    /// <summary>Ein platziertes Gebäude samt Baufortschritt, Lagerbeständen und Störungen.</summary>
    public sealed class Building
    {
        public readonly int Id;
        public readonly BuildingType Type;
        public readonly int Faction;
        public readonly Cell Origin;

        /// <summary>0..1 Baufortschritt.</summary>
        public float Progress;
        public float Health;
        public int Level = 1;
        /// <summary>Angelieferte Baumaterialien.</summary>
        public readonly GoodsBag Materials = new GoodsBag();
        public readonly GoodsBag Inputs = new GoodsBag();
        public readonly GoodsBag Outputs = new GoodsBag();
        public readonly GoodsBag Stored = new GoodsBag();
        /// <summary>Von Boten bereits zugesagte Lieferungen.</summary>
        public readonly GoodsBag Incoming = new GoodsBag();
        /// <summary>Fortschritt des laufenden Produktionsschritts 0..1 (-1 = keiner).</summary>
        public float Production = -1f;
        /// <summary>Lieferfaden: Waren von hier gehen bevorzugt dorthin.</summary>
        public Building DeliveryTarget;
        public float StuckSeconds;
        /// <summary>Klartext, was klemmt (null = alles gut).</summary>
        public string Problem;
        public float ShootCooldown;
        /// <summary>Würfe, die der Wachturm aus dem angebrochenen Stein noch hat.</summary>
        public int Shots;
        /// <summary>Sekunden seit dem letzten Treffer (für Alarm und Anzeige).</summary>
        public float SinceHit = 999f;
        public bool Destroyed;
        /// <summary>Feld auf magerem Boden: halber Ertrag.</summary>
        public bool Poor;
        /// <summary>Feld mit Zaun: kein Hase kommt herein.</summary>
        public bool Fenced;
        /// <summary>Feld, über das gerade jemand wacht.</summary>
        public bool Guarded;
        /// <summary>So viele Hasen sitzen gerade auf dem Feld.</summary>
        public int Hares;

        public Building(int id, BuildingType type, int faction, Cell origin, bool complete)
        {
            Id = id; Type = type; Faction = faction; Origin = origin;
            Progress = complete ? 1f : 0f;
            Health = complete ? type.Health : type.Health * 0.3f;
        }

        public bool IsComplete => Progress >= 1f;
        public Vec2 Center => new Vec2(Origin.X + Type.Size * 0.5f, Origin.Y + Type.Size * 0.5f);
        /// <summary>Stelle vor der Tür (Südseite).</summary>
        public Vec2 Door => Type.Walkable ? Center : new Vec2(Origin.X + Type.Size * 0.5f, Origin.Y - 0.4f);

        public bool Covers(Vec2 p, float margin = 0f) =>
            p.X >= Origin.X - margin && p.Y >= Origin.Y - margin &&
            p.X <= Origin.X + Type.Size + margin && p.Y <= Origin.Y + Type.Size + margin;

        public float DistanceTo(Vec2 p)
        {
            float dx = Math.Max(Math.Max(Origin.X - p.X, 0), p.X - Origin.X - Type.Size);
            float dy = Math.Max(Math.Max(Origin.Y - p.Y, 0), p.Y - Origin.Y - Type.Size);
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Stau: Für die nächste Ladung ist im Ausgang kein Platz mehr.</summary>
        public bool Jammed => IsComplete && Type.Recipe != null &&
                              Outputs[Type.Recipe.Output] + Type.Recipe.Amount > Type.OutputCapacity;

        public bool HasAllMaterials => Materials.Contains(Type.Cost);

        /// <summary>Fertig, aber so angeschlagen, dass sich eine Reparatur lohnt.</summary>
        public bool IsDamaged => IsComplete && Health < Type.Health * Balance.DamagedBelow;

        /// <summary>Material, das die Reparatur des jetzigen Schadens braucht.</summary>
        public int RepairNeed(Good g)
        {
            int full = (Type.RepairBase ?? Type.Cost)[g];
            float missing = 1f - Health / Type.Health;
            return full == 0 || missing <= 0 ? 0 : (int)Math.Ceiling(full * Balance.RepairShare * missing - 0.001f);
        }

        public bool HasRepairMaterials
        {
            get
            {
                foreach (var g in Goods.All) if (Materials[g] < RepairNeed(g)) return false;
                return true;
            }
        }

        /// <summary>Verbrauchsmaterial oder Rohstoff, den das fertige Gebäude in <see cref="Inputs"/> sammelt.</summary>
        private int InputTarget(Good g) =>
            Type.Recipe != null && Type.Recipe.Inputs[g] > 0 ? Type.InputCapacity : Type.Supplies[g];

        /// <summary>Wie viele Stück dieser Ware das Gebäude noch haben möchte (ohne schon zugesagte).</summary>
        public int Demand(Good g)
        {
            if (!IsComplete) return Math.Max(0, Type.Cost[g] - Materials[g] - Incoming[g]);
            int wanted = Math.Max(0, InputTarget(g) - Inputs[g]);
            if (IsDamaged) wanted += Math.Max(0, RepairNeed(g) - Materials[g]);
            return Math.Max(0, wanted - Incoming[g]);
        }

        public int FreeStorage(Good g)
        {
            if (!IsComplete || !Type.Stores(g)) return 0;
            int free = Type.StorageCapacity - Stored.Total - Incoming.Total;
            if (Type.PerGoodCapacity > 0) free = Math.Min(free, Type.PerGoodCapacity - Stored[g] - Incoming[g]);
            return Math.Max(0, free);
        }

        /// <summary>
        /// Kann ein Lieferfaden von hier dorthin je etwas bewegen? Gefragt ist, was dieses Haus hergeben kann
        /// und ob das Ziel so etwas braucht oder noch Platz dafür hat. Unterwegs befindliche Waren und gerade
        /// gefüllte Eingänge zählen nicht, sonst flackerte die Antwort.
        /// </summary>
        public bool Feeds(Building to)
        {
            foreach (var g in Goods.All)
                if (Offers(g) && to.Takes(g)) return true;
            return false;
        }

        private bool Offers(Good g) => Type.Recipe != null ? Type.Recipe.Output == g : Type.Stores(g);

        private bool Takes(Good g)
        {
            if (!IsComplete) return Type.Cost[g] > Materials[g];
            if (InputTarget(g) > 0 || IsDamaged && RepairNeed(g) > Materials[g]) return true;
            return Type.Stores(g) && Stored.Total < Type.StorageCapacity &&
                   (Type.PerGoodCapacity == 0 || Stored[g] < Type.PerGoodCapacity);
        }

        public void Receive(Good g, int n)
        {
            if (!IsComplete || IsDamaged && Materials[g] < RepairNeed(g)) Materials.Add(g, n);
            else if (InputTarget(g) > 0) Inputs.Add(g, n);
            else Stored.Add(g, n);
        }

        /// <summary>Geschätzte Restbauzeit bei voller Besetzung.</summary>
        public float EstimatedSecondsLeft => (1f - Progress) * Type.BuildSeconds / Type.MaxBuilders;
    }
}
