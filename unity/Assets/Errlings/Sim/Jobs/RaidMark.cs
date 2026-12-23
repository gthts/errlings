namespace Errlings.Sim
{
    /// <summary>
    /// Eine Fahne, zu der die Raufbolde eines Volks laufen: Dort stürzen sie sich auf Gegner und reißen
    /// gegnerische Häuser im Umkreis ein, bis die Marke entfernt wird.
    /// </summary>
    public sealed class RaidMark
    {
        /// <summary>Umkreis, in dem Raufbolde an der Marke zupacken.</summary>
        public const float Radius = 4f;
        /// <summary>So viele Marken darf ein Volk gleichzeitig setzen.</summary>
        public const int PerFaction = 3;

        public readonly int Id, Faction;
        public readonly Vec2 Position;
        public bool Removed;

        public RaidMark(int id, int faction, Vec2 position) { Id = id; Faction = faction; Position = position; }
    }
}
