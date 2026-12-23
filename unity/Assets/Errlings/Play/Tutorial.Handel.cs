using Errlings.Sim;

namespace Errlings.Play
{
    /// <summary>Teil 2: Engpässe erkennen und beheben, Lieferfaden, Fisch, Lager, Karawane, Aufwertung.</summary>
    public sealed partial class Tutorial
    {
        private int _houses;

        private void Trading()
        {
            var mill = Own(BuildingKind.Sawmill);
            var bakery = Own(BuildingKind.Bakery);

            Add("Ein fertiges Dorf", "Hier wird schon gearbeitet, aber es hakt:\nÜber zwei Häusern hängt eine\nGewitterwolke.").Enter = () => Show(mill.Center, 18);
            Add("Nachsehen", "Haltet die Lupe drei Sekunden auf das\nSägewerk (Dach mit Sägeblatt). Die\nTafel sagt, was klemmt.",
                () => Any(p => p.LookedAtBuilding == mill && p.BuildingLook >= BuildingLookSeconds)).Enter = () => Show(mill.Center, 13);
            Add("Ausgang voll", "Das Sägewerk kann keine Bretter mehr\nablegen. Setzt einen Errling auf das\nRathaus: Als Bote räumt er ab.",
                () => mill.Outputs.Total < mill.Type.OutputCapacity - 1);
            Add("Es fehlt Nachschub", "Der Bäckerei fehlt Korn. Setzt einen\nErrling auf das Feld, der Bote bringt\ndie Ernte hin.",
                () => WorksAt(BuildingKind.Field) && (bakery.Inputs.Total > 0 || bakery.Production >= 0 || bakery.Outputs.Total > 0))
                .Enter = () => Show(bakery.Center, 16);
            Add("Stapel lesen", "Links neben einem Haus liegt, was es\nverarbeitet, rechts, was fertig ist.\nLeer links oder voll rechts heißt:\nHier fehlt ein Bote oder Nachschub.");
            Add("Lieferfaden", "Neues Werkzeug! Wählt den Lieferfaden,\ntippt auf das Sägewerk und dann auf das\nLagerhaus: Bretter gehen nun dorthin.",
                () => _sim.Buildings.Exists(b => b.Faction == 0 && b.DeliveryTarget != null));
            Add("Fischerhütte", "Plant eine Fischerhütte und baut sie.\nSie räuchert den Fang.",
                () => Has(BuildingKind.FisherHut, true));
            Add("Angeln", "Setzt einen Errling auf das Wasser nah\nam Ufer: Er angelt.", () => Working(JobKind.Fish));
            Add("Räuchern", "Setzt einen Errling in die Fischerhütte.",
                () => WorksAt(BuildingKind.FisherHut));
            Add("Holzstapel", "Baut einen Holzstapel nah am Wald,\ndann laufen die Holzfäller kürzer.",
                () => Has(BuildingKind.LogPile, true));
            Add("Wohnraum", "Baut ein weiteres Wohnhaus: mehr\nBetten bringen mehr Nachwuchs.",
                () => _sim.Buildings.FindAll(b => b.Faction == 0 && b.Type.Kind == BuildingKind.House && b.IsComplete).Count > _houses)
                .Enter = () => _houses = _sim.Buildings.FindAll(b => b.Faction == 0 && b.Type.Kind == BuildingKind.House && b.IsComplete).Count;
            Add("Der Hafen", "Hier legt der Händler an. Setzt einen\nErrling auf den Hafen: Er belädt die\nKarawane mit 8 Waren aus dem Lager.",
                () => Working(JobKind.Caravan)).Enter = () => Show(_sim.Harbors[0].Center, 18);
            Add("Gold", "Wartet, bis die Karawane mit dem Gold\nzurück ist. Solange könnt ihr euch um\ndas Dorf kümmern.",
                () => _sim.StockOf(0, Good.Gold) >= 6);
            Add("Rathaus aufwerten", "Tippt mit der Hand auf das Rathaus und\nwertet es auf. Das schaltet Raufschule\nund Wachturm frei.",
                () => _sim.TownHall(0).Level >= 2).Enter = () => Show(_sim.TownHall(0).Center);
            Add("Handel geschafft!", "Ihr erkennt Engpässe und handelt.\nTeil 3 zeigt, wie man sich wehrt.");
        }
    }
}
