using System.Collections.Generic;

namespace Errlings.Sim
{
    public enum BuildingKind { TownHall, House, Field, LogPile, Warehouse, Sawmill, Bakery, FisherHut, BrawlSchool, Watchtower, Harbor }

    /// <summary>Verarbeitung: verbraucht Eingaben und erzeugt nach <see cref="Seconds"/> Arbeit die Ausgabe.</summary>
    public sealed class Recipe
    {
        public readonly GoodsBag Inputs;
        public readonly Good Output;
        public readonly int Amount;
        public readonly float Seconds;
        public Recipe(GoodsBag inputs, Good output, int amount, float seconds)
        {
            Inputs = inputs; Output = output; Amount = amount; Seconds = seconds;
        }
    }

    /// <summary>Unveränderliche Stammdaten eines Gebäudetyps (siehe docs/datenformate.md).</summary>
    public sealed class BuildingType
    {
        public BuildingKind Kind;
        private string _name, _description;
        /// <summary>Anzeigename in der gewählten Sprache.</summary>
        public string Name { get => Loc.T(_name); set => _name = value; }
        public string Description { get => Loc.T(_description); set => _description = value; }
        public int Size = 2;
        public GoodsBag Cost = new GoodsBag();
        public float BuildSeconds = 40;
        public int MaxBuilders = 2;
        public int MaxWorkers;
        public float Health = 150;
        public int Beds;
        public Recipe Recipe;
        public int InputCapacity = 6;
        public int OutputCapacity = 6;
        /// <summary>0 = kein Lager.</summary>
        public int StorageCapacity;
        /// <summary>null = alle Waren.</summary>
        public HashSet<Good> Accepts;
        public bool Walkable;
        public bool Buildable = true;
        public int RequiredTownHallLevel = 1;
        public BuildingKind? RequiredBuilding;

        /// <summary>Höchstmenge je Ware im Lager (0 = nur die Gesamtgrenze).</summary>
        public int PerGoodCapacity;
        /// <summary>Verbrauchsmaterial, das ein fertiges Gebäude vorrätig halten will (Ausbildung, Munition).</summary>
        public GoodsBag Supplies = new GoodsBag();
        /// <summary>Grundlage der Reparaturkosten; null = die Baukosten.</summary>
        public GoodsBag RepairBase;

        public bool IsStorage => StorageCapacity > 0;
        public bool Stores(Good g) => IsStorage && (Accepts == null || Accepts.Contains(g));
    }

    /// <summary>Alle Gebäudetypen. Balancing-Werte stehen nur hier.</summary>
    public static class BuildingCatalog
    {
        private static readonly Dictionary<BuildingKind, BuildingType> Types = new Dictionary<BuildingKind, BuildingType>();
        /// <summary>Reihenfolge im Baumenü.</summary>
        public static readonly List<BuildingType> All = new List<BuildingType>();

        public static BuildingType Get(BuildingKind kind) => Types[kind];

        private static void Add(BuildingType t) { Types[t.Kind] = t; All.Add(t); }

        static BuildingCatalog()
        {
            Add(new BuildingType { Kind = BuildingKind.TownHall, Name = "Rathaus", Description = "Zentrales Lager, schaltet Gebäude frei",
                Size = 3, Buildable = false, Health = 600, Beds = 6, StorageCapacity = 150, PerGoodCapacity = 40,
                RepairBase = new GoodsBag((Good.Plank, 10), (Good.Stone, 10)) });
            Add(new BuildingType { Kind = BuildingKind.House, Name = "Wohnhaus", Description = "4 Betten, hier wächst Nachwuchs",
                Cost = new GoodsBag((Good.Log, 4), (Good.Stone, 2)), Beds = 4, MaxBuilders = 2 });
            Add(new BuildingType { Kind = BuildingKind.Field, Name = "Feld", Description = "Korn; braun nur halb",
                Cost = new GoodsBag((Good.Log, 1)), BuildSeconds = 16, MaxBuilders = 2, MaxWorkers = 2, Walkable = true, Health = 60,
                Recipe = new Recipe(new GoodsBag(), Good.Grain, 2, 24), OutputCapacity = 8 });
            Add(new BuildingType { Kind = BuildingKind.LogPile, Name = "Holzstapel", Description = "Lagert Stämme nahe am Wald",
                Size = 2, Cost = new GoodsBag((Good.Stone, 1)), BuildSeconds = 10, MaxBuilders = 1, Health = 80,
                StorageCapacity = 40, Accepts = new HashSet<Good> { Good.Log } });
            Add(new BuildingType { Kind = BuildingKind.Warehouse, Name = "Lagerhaus", Description = "Lagert alles außer Stämmen",
                Cost = new GoodsBag((Good.Log, 3), (Good.Stone, 4)), StorageCapacity = 120, PerGoodCapacity = 40, Health = 220,
                Accepts = new HashSet<Good> { Good.Plank, Good.Stone, Good.Grain, Good.Bread, Good.Fish, Good.SmokedFish, Good.Gold } });
            Add(new BuildingType { Kind = BuildingKind.Sawmill, Name = "Sägewerk", Description = "Stämme werden Bretter",
                Cost = new GoodsBag((Good.Log, 4), (Good.Stone, 3)), MaxWorkers = 1,
                Recipe = new Recipe(new GoodsBag((Good.Log, 1)), Good.Plank, 2, 12) });
            Add(new BuildingType { Kind = BuildingKind.FisherHut, Name = "Fischerhütte", Description = "Räuchert den Fang",
                Cost = new GoodsBag((Good.Log, 3), (Good.Stone, 1)), MaxWorkers = 1,
                Recipe = new Recipe(new GoodsBag((Good.Fish, 1)), Good.SmokedFish, 2, 12) });
            Add(new BuildingType { Kind = BuildingKind.Bakery, Name = "Bäckerei", Description = "Aus Korn wird Brot",
                Cost = new GoodsBag((Good.Plank, 4), (Good.Stone, 4)), MaxWorkers = 1, RequiredBuilding = BuildingKind.Sawmill,
                Recipe = new Recipe(new GoodsBag((Good.Grain, 2)), Good.Bread, 3, 16) });
            Add(new BuildingType { Kind = BuildingKind.BrawlSchool, Name = "Raufschule", Description = "Macht aus Errlingen Raufbolde",
                Size = 3, Cost = new GoodsBag((Good.Plank, 8), (Good.Stone, 6)), BuildSeconds = 60, MaxBuilders = 3, MaxWorkers = 2,
                RequiredTownHallLevel = 2, Health = 260,
                Supplies = new GoodsBag((Good.Plank, 6), (Good.Bread, 4)) });
            Add(new BuildingType { Kind = BuildingKind.Watchtower, Name = "Wachturm", Description = "Wirft Matschkugeln auf Eindringlinge",
                Cost = new GoodsBag((Good.Plank, 4), (Good.Stone, 8)), BuildSeconds = 45, RequiredTownHallLevel = 2, Health = 300, MaxWorkers = 1,
                Supplies = new GoodsBag((Good.Stone, 6)) });
            Add(new BuildingType { Kind = BuildingKind.Harbor, Name = "Hafen", Description = "Karawanen tauschen Waren gegen Gold",
                Size = 2, Buildable = false, Health = 9999 });
        }
    }
}
