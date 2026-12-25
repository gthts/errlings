using System;
using Errlings.Sim;

namespace Errlings.Logic
{
    /// <summary>Alle Texte, die den Zustand der Welt beschreiben (Lupe, Menüs, Übersicht, Kopfzeile).</summary>
    public static class Descriptions
    {
        public static string Bar(float fraction)
        {
            int n = Math.Max(0, Math.Min(8, (int)Math.Round(fraction * 8)));
            return new string('■', n) + new string('□', 8 - n);
        }

        public static string Describe(Simulation sim, Errling e)
        {
            var doing = e.Activity != null ? e.Activity.Label : e.Job.Label;
            var text = $"Wesen: {Traits.Name(e.Trait)}\nist {Traits.Name(e.Feeling)}\nLaune  {Bar(e.Mood / 100f)}\n" +
                       $"Kraft   {Bar(1f - e.Tiredness / Balance.WorkHoursUntilTired)}\n{doing}";
            if (e.IsFighter) text += $"\nRaufbold, Sold für {Math.Max(0.1f, e.PaidSeconds / 60f):0.0} min";
            if (e.Job is FightJob fight && fight.Mark != null && e.RationSeconds <= 0) text += "\nohne Proviant: halbe Kraft";
            if (e.IsChild) text += "\nnoch ein Kind";
            if (e.IsWary(sim.Time)) text += "\nverschreckt: nicht mehr drohen";
            if (e.Activity == null && e.Monotony > Balance.BoredAfterHours) text += "\nwill mal was anderes tun";
            if (e.RumorSeconds > 0) text += "\ngrübelt über ein Gerücht";
            var complaint = sim.ComplaintOf(e);
            if (complaint != null) text += "\n" + complaint;
            return text;
        }

        private static int Jobs(Simulation sim, int faction, JobKind kind) => sim.Errlings.FindAll(e => e.Faction == faction && e.Job.Kind == kind).Count;

        /// <summary>Kommt Nachwuchs, und wenn nein, woran liegt es?</summary>
        public static string Children(Simulation sim, int faction)
        {
            var look = PopulationSystem.Look(sim, faction);
            if (look.Possible) return $"Nachwuchs unterwegs: {sim.Population.Progress(faction) * 100:0} %";
            var text = "Kein Nachwuchs:";
            if (look.Crowded) return text + "\ndas Volk ist vollzählig";
            if (look.People < 2) text += "\nzu wenige Errlinge";
            if (look.NoBed) text += $"\nkein Bett frei ({look.People} von {look.Beds})";
            if (look.BadMood) text += $"\nLaune zu schlecht ({look.Mood:0} von {Balance.ChildMood})";
            if (look.Hungry) text += $"\nzu wenig {{Food}} Essen ({look.Food} von {look.FoodNeeded})";
            return text;
        }

        public static string Describe(Simulation sim, Building b)
        {
            var text = b.Type.Description;
            if (b.Type.Kind == BuildingKind.Field) text = b.Poor ? "Korn, magerer Boden:\nhalber Ertrag" : "Ein Bauer erntet hier Korn";
            if (b.Type.Kind == BuildingKind.Field && b.IsComplete)
            {
                if (b.Fenced) text += "\nZaun: Kaningos bleiben draußen";
                else if (b.Hares > 0) text += $"\nKaningos auf dem Feld: {b.Hares}";
            }
            if (!b.IsComplete) text += $"\nim Bau: {b.Progress * 100:0} %";
            else if (b.Type.Beds > 0) text += $"\n{b.Type.Beds} Betten";
            if (b.IsComplete && b.Type.Kind == BuildingKind.House) text += "\n" + Children(sim, b.Faction);
            if (b.IsComplete && b.Type.Recipe != null)
            {
                var recipe = b.Type.Recipe;
                string needs = "";
                foreach (var (good, n) in recipe.Inputs.Items()) needs += $"{n} {GoodTokens.Of(good)} ";
                text += needs.Length > 0 ? $"\n{needs}ergibt {recipe.Amount} {GoodTokens.Of(recipe.Output)}" : "";
                foreach (var (good, _) in recipe.Inputs.Items())
                    text += $"\nEingang: {b.Inputs[good]}/{b.Type.InputCapacity} {GoodTokens.Of(good)}";
                text += $"\nAusgang: {b.Outputs[recipe.Output]}/{b.Type.OutputCapacity} {GoodTokens.Of(recipe.Output)}";
            }
            if (!b.IsComplete)
            {
                text += "\nMaterial:";
                foreach (var (good, n) in b.Type.Cost.Items()) text += $" {b.Materials[good]}/{n} {GoodTokens.Of(good)}";
            }
            if (b.Type.Kind == BuildingKind.TownHall && b.Level < 2)
            {
                text += "\nAufwerten kostet:";
                foreach (var (good, n) in UpgradeTownHall.Cost.Items()) text += $" {n} {GoodTokens.Of(good)}";
            }
            if (b.Type.Kind == BuildingKind.Field && b.IsComplete && !b.Fenced)
                text += $"\nZaun kostet: {Balance.FencePlanks} {GoodTokens.Of(Good.Plank)}";
            if (b.DeliveryTarget != null) text += "\nLieferfaden: " + b.DeliveryTarget.Type.Name;
            if (b.Type.MaxWorkers > 0 && b.IsComplete)
            {
                var kind = b.Type.Kind == BuildingKind.BrawlSchool ? JobKind.Train :
                           b.Type.Kind == BuildingKind.Watchtower ? JobKind.Guard : JobKind.Workshop;
                if (b.Type.Kind == BuildingKind.Field)
                {
                    text += $"\nBauern: {sim.CountJobs(b, kind)}/{b.Type.MaxWorkers} (zu zweit doppelt so schnell)";
                    if (!b.Fenced) text += $"\nKaningos-Schreck: {sim.CountJobs(b, JobKind.FieldGuard)}/1";
                }
                else text += $"\n{(kind == JobKind.Guard ? "Wache" : "Arbeiter")} {sim.CountJobs(b, kind)}/{b.Type.MaxWorkers}";
            }
            if (b.Type.IsStorage)
            {
                // Knapp halten: Je kürzer die Tafel, desto größer ihre Schrift.
                text += $"\nBoten im Dorf: {Jobs(sim, b.Faction, JobKind.Carrier)}";
                text += $"\nLager {b.Stored.Total}/{b.Type.StorageCapacity}";
                if (b.Type.PerGoodCapacity > 0) text += $" (je Ware {b.Type.PerGoodCapacity})";
                int column = 0;
                foreach (var (good, n) in b.Stored.Items())
                    text += (column++ % 3 == 0 ? "\n" : "   ") + $"{GoodTokens.Of(good)} {n}";
            }
            if (b.Type.Kind == BuildingKind.BrawlSchool)
            {
                text += "\nAusbildung je:";
                foreach (var (good, n) in TrainJob.Cost.Items()) text += $" {n} {GoodTokens.Of(good)}";
                text += "\nSold: 1 {Gold} je Tag";
            }
            if (b.Type.Kind == BuildingKind.Watchtower) text += $"\n1 {{Stone}} = {Balance.ThrowsPerStone} Würfe";
            if (b.IsComplete && b.Type.Supplies.Total > 0)
            {
                text += "\nVorrat:";
                foreach (var (good, _) in b.Type.Supplies.Items()) text += $" {b.Inputs[good]} {GoodTokens.Of(good)}";
            }
            if (b.IsDamaged)
            {
                text += $"\nbeschädigt: {100 * b.Health / b.Type.Health:0} %\nReparatur:";
                foreach (var g in Goods.All)
                    if (b.RepairNeed(g) > 0) text += $" {b.RepairNeed(g)} {GoodTokens.Of(g)}";
            }
            if (b.Problem != null) text += "\n" + GoodTokens.Replace(b.Problem);
            return text;
        }

        /// <summary>Zeile im Baumenü: Name und Kosten, oder was noch fehlt.</summary>
        public static string BuildEntry(Simulation sim, int faction, BuildingType type)
        {
            string text = type.Name + "   ";
            if (sim.IsUnlocked(type.Kind, faction))
                foreach (var (good, n) in type.Cost.Items()) text += $"{n} {GoodTokens.Of(good)}  ";
            else
                text += type.RequiredTownHallLevel > 1 ? "(Rathaus aufwerten)" : $"(erst {BuildingCatalog.Get(type.RequiredBuilding.Value).Name})";
            return text;
        }

        /// <summary>„Unser Volk“: links die Errlinge, rechts Arbeit und Zeichenerklärung.</summary>
        public static (string people, string work) Overview(Simulation sim, int faction)
        {
            var mine = sim.Errlings.FindAll(e => e.Faction == faction);
            int idle = 0, asleep = 0, distracted = 0, unhappy = 0, fighters = 0;
            float mood = 0;
            foreach (var e in mine)
            {
                mood += e.Mood;
                if (e.IsAsleep) asleep++;
                else if (e.Activity != null && e.Activity.IsDistraction) distracted++;
                else if (e.Job.Kind == JobKind.Idle && !e.IsChild) idle++;
                if (e.Mood < 45) unhappy++;
                if (e.IsFighter) fighters++;
            }
            int enemy = sim.Errlings.FindAll(e => e.Faction != faction).Count;
            string people = $"Errlinge: {mine.Count}\nRaufbolde: {fighters}\nohne Arbeit: {idle}\nabgelenkt: {distracted}\n" +
                            $"schlafen: {asleep}\nschlecht gelaunt: {unhappy}\nLaune  {Bar(mine.Count > 0 ? mood / mine.Count / 100f : 0)}\n" +
                            $"Essen im Vorrat: {sim.FoodStock(faction)}\nGegner: {enemy}";
            string work = $"Boten {Jobs(sim, faction, JobKind.Carrier)} · Bau {Jobs(sim, faction, JobKind.Build)}\nHolz {Jobs(sim, faction, JobKind.Lumber)} · Stein {Jobs(sim, faction, JobKind.Mine)}\n \n" +
                          "{Log} Stämme  {Plank} Bretter\n{Stone} Steine  {Grain} Korn\n{Bread} Brot  {Fish} Fisch\n" +
                          "{Smoked} Räucherfisch  {Gold} Gold\n{Food} Essen  {Person} Errlinge\n{Idle} ohne Arbeit  {Store} Lager";
            return (people, work);
        }

        /// <summary>Belegter und gesamter Lagerplatz aller eigenen Lager.</summary>
        private static string StoreUse(Simulation sim, int faction)
        {
            int used = 0, room = 0;
            foreach (var b in sim.Buildings)
                if (b.Faction == faction && b.IsComplete && b.Type.IsStorage)
                {
                    used += b.Stored.Total;
                    room += b.Type.StorageCapacity;
                }
            return $"{{Store}} {used}/{room}";
        }

        /// <summary>
        /// Anteil von Volk 0 an der gemeinsamen Stärke (0 bis 1, grob): jeder Errling zählt 1, jedes fertige
        /// Haus 2, jeder Raufbold zusätzlich 3.
        /// </summary>
        public static float PowerShare(Simulation sim)
        {
            var power = new float[2];
            foreach (var e in sim.Errlings)
                if (!e.Gone) power[e.Faction] += e.IsFighter ? 4 : 1;
            foreach (var b in sim.Buildings)
                if (!b.Destroyed && b.IsComplete && b.Type.Kind != BuildingKind.Harbor) power[b.Faction] += 2;
            float total = power[0] + power[1];
            return total <= 0 ? 0.5f : power[0] / total;
        }

        public static string Status(Simulation sim, int faction)
        {
            var mine = sim.Errlings.FindAll(e => e.Faction == faction);
            int idle = mine.FindAll(e => !e.IsChild && e.Job.Kind == JobKind.Idle && e.Activity == null).Count;
            // Weniger Portionen als Mäuler: Die Zahl wird rot.
            int food = sim.FoodStock(faction);
            var stock = !sim.Settings.Calm && food < mine.Count ? $"<color=#c4392f>{food}</color>" : food.ToString();
            return $"{{Log}} {sim.StockOf(faction, Good.Log)}   {{Plank}} {sim.StockOf(faction, Good.Plank)}   " +
                   $"{{Stone}} {sim.StockOf(faction, Good.Stone)}   {{Gold}} {sim.StockOf(faction, Good.Gold)}\n" +
                   $"{{Food}} {stock}   {{Person}} {mine.Count}   {{Idle}} {idle}   {StoreUse(sim, faction)}";
        }
    }
}
