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
            var depot = Own(BuildingKind.Warehouse);
            void Route(Building to) => _sim.Execute(new SetDeliveryRoute(0, mill.Id, to?.Id ?? 0));

            Add(Loc.T("Ein fertiges Dorf"), Loc.T("Hier wird schon gearbeitet, aber es hakt:\nÜber zwei Häusern hängt eine\nGewitterwolke.")).Enter = () => Show(mill.Center, 18);
            Personal(Loc.T("Nachsehen"), Loc.T("Haltet die Lupe drei Sekunden auf das\nSägewerk (Dach mit Sägeblatt). Die\nTafel sagt, was klemmt."),
                p => p.LookedAtBuilding == mill && p.BuildingLook >= BuildingLookSeconds).Enter = () => Show(mill.Center, 13);
            With(Add(Loc.T("Ausgang voll"), Loc.T("Das Sägewerk kann keine Bretter mehr\nablegen. Setzt einen Errling auf das\nRathaus: Als Bote räumt er ab."),
                () => mill.Outputs.Total < mill.Type.OutputCapacity - 1), () => { mill.Outputs.TryRemove(Good.Plank, mill.Outputs[Good.Plank]); Fetch(); });
            With(Add(Loc.T("Es fehlt Nachschub"), Loc.T("Der Bäckerei fehlt Korn. Setzt einen\nErrling auf das Feld, der Bote bringt\ndie Ernte hin."),
                () => WorksAt(BuildingKind.Field) && (bakery.Inputs.Total > 0 || bakery.Production >= 0 || bakery.Outputs.Total > 0)), () => { Staff(BuildingKind.Field); Fetch(); if (bakery.Inputs[Good.Grain] < 2) bakery.Inputs.Add(Good.Grain, 2); })
                .Enter = () => Show(bakery.Center, 16);
            Add(Loc.T("Stapel lesen"), Loc.T("Links neben einem Haus liegt, was es\nverarbeitet, rechts, was fertig ist.\nLeer links oder voll rechts heißt:\nHier fehlt ein Bote oder Nachschub."));
            // Erst absichtlich falsch: So lernt man, einen wirkungslosen Faden zu erkennen.
            var wrong = Add(Loc.T("Lieferfaden"), Loc.T("Neues Werkzeug! Wählt den Lieferfaden,\ntippt auf das Sägewerk und dann zur Probe\nauf die Bäckerei."),
                () => mill.DeliveryTarget != null && !mill.Feeds(mill.DeliveryTarget));
            wrong.Enter = () => { Route(null); Show(mill.Center, 18); };
            wrong.Skip = () => Route(bakery);
            var cut = Add(Loc.T("Grau: wirkungslos"), Loc.T("Der Faden ist grau, denn die Bäckerei\nbraucht keine Bretter. Tippt mit der Hand\nauf das Sägewerk und wählt\n„Lieferfaden lösen“."),
                () => mill.DeliveryTarget == null);
            cut.Skip = () => Route(null);
            var right = Add(Loc.T("Richtig spannen"), Loc.T("Zieht den Faden jetzt vom Sägewerk zum\nLagerhaus. Er ist farbig: Die Bretter\ngehen nun dorthin."),
                () => mill.DeliveryTarget != null && mill.Feeds(mill.DeliveryTarget));
            right.Skip = () => Route(depot);
            With(Add(Loc.T("Fischerhütte"), Loc.T("Plant eine Fischerhütte und baut sie.\nSie räuchert den Fang."),
                () => Has(BuildingKind.FisherHut, true)), () => Ensure(BuildingKind.FisherHut));
            With(Add(Loc.T("Angeln"), Loc.T("Setzt einen Errling auf das Wasser nah\nam Ufer: Er angelt."), () => Working(JobKind.Fish)), () => Fish());
            With(Add(Loc.T("Räuchern"), Loc.T("Setzt einen Errling in die Fischerhütte."),
                () => WorksAt(BuildingKind.FisherHut)), () => Staff(BuildingKind.FisherHut));
            With(Add(Loc.T("Holzstapel"), Loc.T("Baut einen Holzstapel nah am Wald,\ndann laufen die Holzfäller kürzer."),
                () => Has(BuildingKind.LogPile, true)), () => Ensure(BuildingKind.LogPile));
            With(Add(Loc.T("Wohnraum"), Loc.T("Baut ein weiteres Wohnhaus: mehr\nBetten bringen mehr Nachwuchs."),
                () => _sim.Buildings.FindAll(b => b.Faction == 0 && b.Type.Kind == BuildingKind.House && b.IsComplete).Count > _houses), () => Scenario.Build(_sim, 0, BuildingKind.House, 2, -6))
                .Enter = () => _houses = _sim.Buildings.FindAll(b => b.Faction == 0 && b.Type.Kind == BuildingKind.House && b.IsComplete).Count;
            With(Add(Loc.T("Der Hafen"), Loc.T("Hier legt der Händler an. Setzt einen\nErrling auf den Hafen: Er belädt die\nKarawane mit 8 Waren aus dem Lager."),
                () => Working(JobKind.Caravan)), () => Send(_sim.Harbors[0].Center)).Enter = () => Show(_sim.Harbors[0].Center, 18);
            With(Add(Loc.T("Gold"), Loc.T("Wartet, bis die Karawane mit dem Gold\nzurück ist. Solange könnt ihr euch um\ndas Dorf kümmern."),
                () => _sim.StockOf(0, Good.Gold) >= 6), () => _sim.TownHall(0).Stored.Add(Good.Gold, System.Math.Max(0, 6 - _sim.StockOf(0, Good.Gold))));
            With(Add(Loc.T("Rathaus aufwerten"), Loc.T("Tippt mit der Hand auf das Rathaus und\nwertet es auf. Das schaltet Raufschule\nund Wachturm frei."),
                () => _sim.TownHall(0).Level >= 2), () => { if (!_sim.Execute(new UpgradeTownHall(0))) _sim.TownHall(0).Level = 2; }).Enter = () => Show(_sim.TownHall(0).Center);
            Add(Loc.T("Handel geschafft!"), Loc.T("Ihr erkennt Engpässe und handelt.\nTeil 3 zeigt, wie man sich wehrt."));
        }
    }
}
