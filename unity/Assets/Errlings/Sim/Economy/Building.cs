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
        /// <summary>Sekunden seit dem letzten Treffer (für Alarm und Anzeige).</summary>
        public float SinceHit = 999f;
        public bool Destroyed;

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

        /// <summary>Wie viele Stück dieser Ware das Gebäude noch haben möchte (ohne schon zugesagte).</summary>
        public int Demand(Good g)
        {
            if (!IsComplete) return Math.Max(0, Type.Cost[g] - Materials[g] - Incoming[g]);
            if (Type.Recipe == null || Type.Recipe.Inputs[g] == 0) return 0;
            return Math.Max(0, Type.InputCapacity - Inputs[g] - Incoming[g]);
        }

        public int FreeStorage(Good g) =>
            Type.Stores(g) && IsComplete ? Math.Max(0, Type.StorageCapacity - Stored.Total - Incoming.Total) : 0;

        public void Receive(Good g, int n)
        {
            if (!IsComplete) Materials.Add(g, n);
            else if (Type.Recipe != null && Type.Recipe.Inputs[g] > 0) Inputs.Add(g, n);
            else Stored.Add(g, n);
        }

        /// <summary>Geschätzte Restbauzeit bei voller Besetzung.</summary>
        public float EstimatedSecondsLeft => (1f - Progress) * Type.BuildSeconds / Type.MaxBuilders;
    }
}
