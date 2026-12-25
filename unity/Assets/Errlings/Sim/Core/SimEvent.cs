namespace Errlings.Sim
{
    public enum SimEventKind
    {
        Harvested, Delivered, Produced, BuildingPlaced, BuildingFinished, BuildingDestroyed, TreeFelled, Splash, Gossip, Stork,
        Giggle, Grumble, Scare, WakeUp, Born, Defeated, Throw, Trained, Gold, ShipHorn, Upgrade, Eat, Hungry, Victory, Batter, Yawn, Unpaid, Repaired, Hurt, Deserted, PaySoon,
        FoodLow, SiteStalled
    }

    /// <summary>Flüchtige Meldung der Simulation an Darstellung und Ton.</summary>
    public readonly struct SimEvent
    {
        public readonly SimEventKind Kind;
        public readonly Vec2 Position;
        public readonly Vec2 Target;
        /// <summary>Betroffenes Volk oder -1.</summary>
        public readonly int Faction;
        public readonly int SubjectId;
        /// <summary>Zusatz je Art: Ware (Delivered), Gebäudeart + 1 (BuildingDestroyed im Kampf, Deserted), sonst 0.</summary>
        public readonly int Detail;
        public SimEvent(SimEventKind kind, Vec2 position, int faction, int subjectId, Vec2 target, int detail = 0)
        {
            Detail = detail;
            Kind = kind; Position = position; Faction = faction; SubjectId = subjectId; Target = target;
        }
    }
}
