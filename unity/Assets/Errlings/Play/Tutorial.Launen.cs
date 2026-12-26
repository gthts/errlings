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
        private List<Errling> _strays = new List<Errling>(), _idlers = new List<Errling>(), _crowd = new List<Errling>();
        private Errling _victim;
        private Vec2 _meeting;

        private void Moods()
        {
            Add(Loc.T("Sie haben Gefühle"), Loc.T("Jeder Errling hat ein Wesen und eine\nLaune. Schlecht gelaunt arbeiten sie\nlangsamer und lassen sich leicht ablenken."));
            Personal(Loc.T("Kennenlernen"), Loc.T("Haltet die Lupe fünf Sekunden auf\neinen Errling. Die Tafel zeigt Wesen,\nLaune und Kraft."),
                p => p.LookedAtErrling >= LookSeconds).Keep = AskToLook;

            var bored = Add(Loc.T("Immer dasselbe"), Loc.T("Einer hat seine Arbeit satt, seine Laune\nsinkt. Gebt ihm eine andere: Greift ihn\nund setzt ihn woanders hin."),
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

            var gossip = Personal(Loc.T("Tratsch"), Loc.T("Zwei halten ein Schwätzchen. Kitzelt\neinen von ihnen mit dem Zeigefinger,\ndann geht es an die Arbeit zurück."),
                p => (p.Deeds & Deed.Poked) != 0);
            gossip.Skip = () => { foreach (var e in _sim.Errlings) if (e.Activity is GossipActivity) e.Activity = null; };
            gossip.Enter = Chat;
            gossip.Keep = () =>
            {
                if (Waiting(p => true) && !_sim.Errlings.Exists(e => e.Activity is GossipActivity)) Chat();
            };

            var lost = Add(Loc.T("Vergesslich"), Loc.T("Nach einer Ablenkung wissen sie oft\nnicht mehr, was sie taten. Ein rotes X\nzeigt Häuser ohne Arbeiter, Y springt zu\nden Untätigen. Gebt beiden wieder Arbeit."),
                () => _strays.TrueForAll(e => e.Job.Kind != JobKind.Idle));
            lost.Skip = () => { foreach (var e in _strays) Reassign(e, NodeKind.Tree); };
            lost.Enter = () =>
            {
                _strays = new List<Errling> { Worker(JobKind.Workshop), Worker(JobKind.Mine) };
                foreach (var e in _strays) _sim.SetJob(e, new IdleJob());
                Show(_strays[0].Position, 16);
            };

            var sad = Add(Loc.T("Trübsal"), Loc.T("Einer ist traurig, sein Haar ist gelb.\nKitzeln hebt die Laune. Aber nicht\ndauernd, sonst nervt es."),
                () => _sad.Mood >= 42);
            sad.Skip = () => _sad.Mood = 60;
            sad.Enter = () =>
            {
                _sad = Worker(JobKind.Carrier);
                _sad.Mood = 32;
                _sad.PokeCooldown = 0;
                Show(_sad.Position, 11);
            };

            StrictAndKind();

            Add(Loc.T("Der Tageslauf"), Loc.T("Oben links zieht die Sonne: Ein Tag\ndauert fünf Minuten. Nachts und nach\nlanger Arbeit gehen sie heim, essen und\nschlafen. Wohnhäuser geben Betten."));
            var evening = Add(Loc.T("Feierabend"), Loc.T("Die Ersten sind müde. Seht zu, wie sie\nheimgehen, bis einer schläft (Zzz)."),
                () => _sim.Errlings.Exists(e => e.Faction == 0 && e.IsAsleep));
            evening.Enter = () =>
            {
                // Was beim Üben angedroht wurde, ist vergessen.
                foreach (var e in _sim.Errlings) e.Forgive();
                _sim.Settings.Calm = false;
                _sim.SkipTo(DayCycle.Dusk);
                Tire(3);
                Show(_sim.TownHall(0).Center, 18);
            };

            var wake = Add(Loc.T("Wecken"), Loc.T("Wenn es eilt, könnt ihr wecken: einen\nSchläfer kitzeln oder hochheben. Das\nverdirbt aber die Laune."),
                () => Any(p => (p.Deeds & Deed.Woke) != 0));
            wake.Skip = () => { Settle(_sim.Errlings.Find(e => e.Faction == 0 && e.IsAsleep)); Each(p => p.Record(Deed.Woke)); };
            wake.Keep = () =>
            {
                if (!_sim.Errlings.Exists(e => e.Faction == 0 && e.Activity is SleepActivity)) Tire(2);
            };

            Add(Loc.T("Essen und Nachwuchs"), Loc.T("Beim Heimkommen essen sie Brot oder\nFisch. Ohne Essen sinkt die Laune sehr.\nMit genug Essen, freien Betten und guter\nLaune kommt Nachwuchs."));
            Add(Loc.T("Launen geschafft!"), Loc.T("Ausgeschlafen und zufrieden gehen die\nmeisten von selbst wieder ans Werk, die\nanderen stehen herum. Schaut ab und zu\nnach ihnen!"));
        }

        /// <summary>Stupsen gegen Drohen: erst erklärt, dann jede Wirkung einmal ausprobiert.</summary>
        private void StrictAndKind()
        {
            Add(Loc.T("Stupsen oder drohen?"), Loc.T("Stupsen (Zeigefinger) hebt die Laune.\nDrohen (Faust) bringt zwei Minuten lang\nmehr Tempo, kostet aber Laune.\nProbiert aus, wann was hilft."));

            var back = Add(Loc.T("Zurück ans Werk"), Loc.T("Zwei stehen herum. Ein Tipp mit der\nFaust schickt jeden an seine letzte\nArbeit zurück. Stupsen kann das nicht."),
                () => _idlers.TrueForAll(e => e.Job.Kind != JobKind.Idle && e.ThreatSeconds > 0));
            back.Enter = () =>
            {
                _idlers = _sim.Errlings.FindAll(e => e.Faction == 0 && !e.IsChild && e.HeldBy < 0 && e.Activity == null &&
                                                     e.Job.Kind != JobKind.Idle && e.Job.Again(_sim, e) != null);
                if (_idlers.Count > 2) _idlers.RemoveRange(2, _idlers.Count - 2);
                foreach (var e in _idlers) { e.Forgive(); e.ThreatSeconds = 0; _sim.SetJob(e, new IdleJob()); }
                if (_idlers.Count > 0) Show(_idlers[0].Position, 14);
            };
            back.Skip = () => { foreach (var e in _idlers) _sim.Execute(new ThreatenErrling(0, e.Id)); };

            var all = Personal(Loc.T("Alle auf einmal"), Loc.T("Stehen mehrere beisammen, haltet den\nTrigger mit der Faust eine Sekunde:\nDas droht allen im Umkreis."),
                p => (p.Deeds & Deed.ThreatenedMany) != 0);
            all.Enter = Gather;
            // Wer davonschlendert, wird zurückgeholt.
            all.Keep = () =>
            {
                foreach (var e in _crowd)
                    if (e.HeldBy < 0 && Vec2.Distance(e.Position, _meeting) > 1.8f) e.Position = _meeting;
            };
            all.Skip = () => _sim.Execute(new ThreatenGroup(0, _meeting));

            var fright = Add(Loc.T("Zu viel des Guten"), Loc.T("Droht diesem hier dreimal nacheinander.\nNach dem zweiten Mal zittert er,\nbeim dritten läuft er davon."),
                () => _victim.FearSeconds > 0);
            fright.Enter = () =>
            {
                _victim = Worker(JobKind.Mine);
                _victim.Forgive();
                _victim.Activity = null;
                _victim.Mood = 75;
                Show(_victim.Position, 11);
            };
            fright.Skip = () =>
            {
                for (int i = 0; i < Balance.FrightsToFlee && _victim.FearSeconds <= 0; i++)
                    _sim.Execute(new ThreatenErrling(0, _victim.Id));
            };

            var comfort = Add(Loc.T("Wieder gut machen"), Loc.T("Jetzt hat er Angst und gelbes Haar.\nStupst ihn: Das beruhigt und hebt die\nLaune."),
                () => _victim.Mood >= 42 && !(_victim.Activity is PanicActivity));
            comfort.Enter = () =>
            {
                _victim.Mood = 32;
                _victim.PokeCooldown = 0;
                Show(_victim.Position, 11);
            };
            comfort.Skip = () => { _victim.Forgive(); _victim.Mood = 60; };

            Add(Loc.T("Merkt euch"), Loc.T("Stupsen: für die Laune, gern öfter.\nDrohen: wenn es eilt oder einer\nherumsteht. Höchstens zweimal in fünf\nMinuten."));
        }

        /// <summary>Stellt drei Untätige vor dem Rathaus zusammen.</summary>
        private void Gather()
        {
            _crowd = _sim.Errlings.FindAll(e => e.Faction == 0 && !e.IsChild && e.HeldBy < 0 && !e.InTower);
            if (_crowd.Count > 3) _crowd.RemoveRange(3, _crowd.Count - 3);
            _meeting = _sim.TownHall(0).Door + new Vec2(0, -1.5f);
            if (!_sim.Map.IsWalkable(_meeting.ToCell())) _meeting = _sim.TownHall(0).Door;
            for (int i = 0; i < _crowd.Count; i++)
            {
                var e = _crowd[i];
                e.Forgive();
                e.Activity = null;
                e.Position = _meeting + new Vec2((i - 1) * 0.6f, 0);
                _sim.SetJob(e, new IdleJob());
            }
            Show(_meeting, 11);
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
