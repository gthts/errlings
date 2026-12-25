using System.Collections.Generic;
using Errlings.Sim;

namespace Errlings.Play
{
    /// <summary>
    /// Teil 4: Launen, Ablenkungen und der Tageslauf. Anfangs ruhig, damit jede Lage gezielt vorgeführt
    /// werden kann; ab dem Feierabend laufen Müdigkeit und Ablenkung wie im Spiel.
    /// </summary>
    public sealed partial class Tutorial
    {
        private Errling _bored, _sad;
        private JobKind _boredJob;
        private List<Errling> _strays = new List<Errling>();

        private void Moods()
        {
            Add("Sie haben Gefühle", "Jeder Errling hat ein Wesen und eine\nLaune. Schlecht gelaunt arbeiten sie\nlangsamer und lassen sich leicht ablenken.");
            Personal("Kennenlernen", "Haltet die Lupe fünf Sekunden auf\neinen Errling. Die Tafel zeigt Wesen,\nLaune und Kraft.",
                p => p.LookedAtErrling >= LookSeconds).Keep = AskToLook;

            var bored = Add("Immer dasselbe", "Einer hat seine Arbeit satt, seine Laune\nsinkt. Gebt ihm eine andere: Greift ihn\nund setzt ihn woanders hin.",
                () => _bored.Job.Kind != _boredJob && _bored.Job.Kind != JobKind.Idle);
            bored.Skip = () => Reassign(_bored, _boredJob == JobKind.Mine ? NodeKind.Tree : NodeKind.Rock);
            bored.Enter = () =>
            {
                _bored = Worker(JobKind.Lumber);
                _boredJob = _bored.Job.Kind;
                _bored.Monotony = Balance.BoredAfterHours + 3;
                _bored.Mood = 40;
                Show(_bored.Position, 11);
            };

            var gossip = Personal("Tratsch", "Zwei halten ein Schwätzchen. Kitzelt\neinen von ihnen mit dem Zeigefinger,\ndann geht es an die Arbeit zurück.",
                p => (p.Deeds & Deed.Poked) != 0);
            gossip.Skip = () => { foreach (var e in _sim.Errlings) if (e.Activity is GossipActivity) e.Activity = null; };
            gossip.Enter = Chat;
            gossip.Keep = () =>
            {
                if (Waiting(p => true) && !_sim.Errlings.Exists(e => e.Activity is GossipActivity)) Chat();
            };

            var lost = Add("Vergesslich", "Nach einer Ablenkung wissen sie oft\nnicht mehr, was sie taten. Ein rotes X\nzeigt Häuser ohne Arbeiter, Y springt zu\nden Untätigen. Gebt beiden wieder Arbeit.",
                () => _strays.TrueForAll(e => e.Job.Kind != JobKind.Idle));
            lost.Skip = () => { foreach (var e in _strays) Reassign(e, NodeKind.Tree); };
            lost.Enter = () =>
            {
                _strays = new List<Errling> { Worker(JobKind.Workshop), Worker(JobKind.Mine) };
                foreach (var e in _strays) _sim.SetJob(e, new IdleJob());
                Show(_strays[0].Position, 16);
            };

            var sad = Add("Trübsal", "Einer ist traurig, sein Haar ist gelb.\nKitzeln hebt die Laune. Aber nicht\ndauernd, sonst nervt es.",
                () => _sad.Mood >= 42);
            sad.Skip = () => _sad.Mood = 60;
            sad.Enter = () =>
            {
                _sad = Worker(JobKind.Carrier);
                _sad.Mood = 32;
                _sad.PokeCooldown = 0;
                Show(_sad.Position, 11);
            };

            Add("Der Tageslauf", "Oben links zieht die Sonne: Ein Tag\ndauert fünf Minuten. Nachts und nach\nlanger Arbeit gehen sie heim, essen und\nschlafen. Wohnhäuser geben Betten.");
            var evening = Add("Feierabend", "Die Ersten sind müde. Seht zu, wie sie\nheimgehen, bis einer schläft (Zzz).",
                () => _sim.Errlings.Exists(e => e.Faction == 0 && e.IsAsleep));
            evening.Enter = () =>
            {
                _sim.Settings.Calm = false;
                _sim.SkipTo(DayCycle.Dusk);
                Tire(3);
                Show(_sim.TownHall(0).Center, 18);
            };

            var wake = Add("Wecken", "Wenn es eilt, könnt ihr wecken: einen\nSchläfer kitzeln oder hochheben. Das\nverdirbt aber die Laune.",
                () => Any(p => (p.Deeds & Deed.Woke) != 0));
            wake.Skip = () => { Settle(_sim.Errlings.Find(e => e.Faction == 0 && e.IsAsleep)); Each(p => p.Record(Deed.Woke)); };
            wake.Keep = () =>
            {
                if (!_sim.Errlings.Exists(e => e.Faction == 0 && e.Activity is SleepActivity)) Tire(2);
            };

            Add("Essen und Nachwuchs", "Beim Heimkommen essen sie Brot oder\nFisch. Ohne Essen sinkt die Laune sehr.\nMit genug Essen, freien Betten und guter\nLaune kommt Nachwuchs.");
            Add("Launen geschafft!", "Ausgeschlafen und zufrieden gehen die\nmeisten von selbst wieder ans Werk, die\nanderen stehen herum. Schaut ab und zu\nnach ihnen!");
        }

        /// <summary>Ein Errling mit dieser Arbeit, notfalls irgendein erwachsener.</summary>
        private Errling Worker(JobKind kind) =>
            _sim.Errlings.Find(e => e.Faction == 0 && e.Job.Kind == kind && e.Activity == null && e.HeldBy < 0) ??
            _sim.Errlings.Find(e => e.Faction == 0 && !e.IsChild && e.HeldBy < 0);

        private void Chat()
        {
            var pair = _sim.Errlings.FindAll(e => e.Faction == 0 && !e.IsChild && e.HeldBy < 0 && e.Activity == null);
            if (pair.Count < 2) return;
            var a = pair[0];
            var b = pair[1];
            var beside = a.Position + new Vec2(0.7f, 0);
            b.Position = _sim.Map.IsWalkable(beside.ToCell()) ? beside : a.Position;
            _sim.Interrupt(a, new GossipActivity(b, 40f));
            _sim.Interrupt(b, new GossipActivity(a, 40f));
            Show(a.Position, 11);
        }

        private void Tire(int count)
        {
            foreach (var e in _sim.Errlings)
            {
                if (count == 0) return;
                if (e.Faction != 0 || e.IsChild || e.HeldBy >= 0 || e.Activity != null) continue;
                e.Tiredness = Balance.WorkHoursUntilTired;
                count--;
            }
        }
    }
}
