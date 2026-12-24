namespace Errlings.Sim
{
    public enum SimEventKind
    {
        Harvested, Delivered, Produced, BuildingPlaced, BuildingFinished, BuildingDestroyed, TreeFelled, Splash, Gossip, Stork,
        Giggle, Grumble, Scare, WakeUp, Born, Defeated, Throw, Trained, Gold, ShipHorn, Upgrade, Eat, Hungry, Victory, Batter, Yawn, Unpaid, Repaired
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
        public SimEvent(SimEventKind kind, Vec2 position, int faction, int subjectId, Vec2 target)
        {
            Kind = kind; Position = position; Faction = faction; SubjectId = subjectId; Target = target;
        }
    }
}
