using System;
using System.Collections.Generic;

namespace Errlings.Sim
{
    /// <summary>Ein Hasen-Känguru: streift tagsüber umher und frisst sich an Feldern fest.</summary>
    public sealed class Hare
    {
        public readonly int Id;
        public Vec2 Position;
        /// <summary>Blickrichtung.</summary>
        public Vec2 Facing = new Vec2(0, -1);
        /// <summary>Feld, auf das er es abgesehen hat, sonst null.</summary>
        public Building Field;
        public bool Moving, Gone;
        public bool Fleeing => Scared > 0;
        internal Vec2? Goal;
        /// <summary>Gefundener Weg in Richtung eines Feldes, sonst null.</summary>
        internal List<Vec2> Way;
        internal int Step;
        internal float Pause, Scared, Stay, Full, Nibble;

        public Hare(int id, Vec2 position) { Id = id; Position = position; }

        /// <summary>Sitzt er mitten auf seinem Feld?</summary>
        public bool OnField => Field != null && Field.Covers(Position);
    }

    /// <summary>
    /// Die Hasen-Kängurus. Sie kommen tagsüber, knabbern hier und da und bleiben an Feldern hängen, bis sie satt
    /// sind, vertrieben werden oder es dämmert. Zäune und eine Wache halten sie fern.
    /// </summary>
    public sealed class HareSystem
    {
        public readonly List<Hare> Hares = new List<Hare>();
        private float _next = Balance.HareFirstSeconds;
        private int _nextId = 1;

        /// <summary>Holt einen Hasen an eine bestimmte Stelle (Karte, Tests).</summary>
        public Hare Add(Vec2 at)
        {
            var hare = new Hare(_nextId++, at);
            Hares.Add(hare);
            return hare;
        }

        public void Tick(Simulation sim, float dt)
        {
            foreach (var b in sim.Buildings) b.Hares = 0;
            if (sim.Settings.Calm) return;
            bool day = sim.Hour < DayCycle.Dusk;
            if (day && (_next -= dt) <= 0) Arrive(sim);

            for (int i = Hares.Count - 1; i >= 0; i--)
            {
                var h = Hares[i];
                // Mit der Dämmerung verschwinden sie nach und nach im Gebüsch.
                if (!day && (DayCycle.IsNight(sim.Hour) || sim.Rng.Chance(dt * 0.15f))) { h.Gone = true; Hares.RemoveAt(i); continue; }
                Move(sim, h, dt);
                if (h.OnField) h.Field.Hares++;
            }
        }

        private void Arrive(Simulation sim)
        {
            _next = sim.Rng.Range(Balance.HareEveryMin, Balance.HareEveryMax);
            if (Hares.Count >= 4 + sim.Map.Width / 12) return;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                var c = new Cell(sim.Rng.Range(1, sim.Map.Width - 1), sim.Rng.Range(1, sim.Map.Height - 1));
                if (!Open(sim, c.Center)) continue;
                bool nearHome = false;
                foreach (var hall in sim.Buildings)
                    if (hall.Type.Kind == BuildingKind.TownHall && Vec2.Distance(hall.Center, c.Center) < 9f) nearHome = true;
                if (nearHome) continue;
                Add(c.Center);
                return;
            }
        }

        private static bool Open(Simulation sim, Vec2 p)
        {
            var c = p.ToCell();
            if (!sim.Map.InBounds(c) || !sim.Map.IsWalkable(c)) return false;
            var b = sim.Map[c].Building;
            return b == null || !b.Fenced;
        }

        /// <summary>Wer beim Zaunbau drin saß, darf noch über die eigene Weide hinaus.</summary>
        private static bool Leaving(Simulation sim, Vec2 from, Vec2 next)
        {
            var here = sim.Map[from.ToCell()].Building;
            return here != null && here.Fenced && sim.Map[next.ToCell()].Building == here;
        }

        private static bool Tempting(Building b) =>
            b.Type.Kind == BuildingKind.Field && b.IsComplete && !b.Destroyed && !b.Fenced && !b.Guarded;

        private int Visitors(Building field)
        {
            int n = 0;
            foreach (var h in Hares) if (h.Field == field) n++;
            return n;
        }

        private void Move(Simulation sim, Hare h, float dt)
        {
            h.Moving = false;
            h.Full = Math.Max(0, h.Full - dt);
            if (h.Field != null)
            {
                if (h.Field.Guarded) Scare(sim, h, h.Field.Center);
                else if (!Tempting(h.Field)) h.Field = null;
                else if (h.OnField)
                {
                    // Satt: Er zieht weiter und lässt Felder eine Weile links liegen.
                    if ((h.Stay -= dt) <= 0) { h.Field = null; h.Full = Balance.HareFullSeconds; h.Goal = null; }
                    else if ((h.Nibble -= dt) <= 0)
                    {
                        h.Nibble = Balance.HareNibbleSeconds;
                        h.Field.Outputs.TryRemove(Good.Grain);
                    }
                }
            }
            if (h.Scared > 0) h.Scared -= dt;
            else if (h.Field == null && h.Full <= 0)
                foreach (var b in sim.Buildings)
                    if (Tempting(b) && Vec2.Distance(b.Center, h.Position) < Balance.HareSmellRange && Visitors(b) < Balance.HaresToRuin)
                    {
                        h.Field = b;
                        h.Stay = sim.Rng.Range(Balance.HareStayMin, Balance.HareStayMax);
                        h.Nibble = Balance.HareNibbleSeconds;
                        h.Goal = null;
                        h.Pause = 0;
                        break;
                    }

            if (h.Pause > 0 && h.Scared <= 0) { h.Pause -= dt; return; }
            if (h.Goal == null) h.Goal = NextGoal(sim, h);
            if (h.Scared > 0 || h.Field != null) h.Way = null;
            var to = h.Goal.Value - h.Position;
            float speed = h.Scared > 0 ? Balance.HareFleeSpeed : Balance.HareSpeed;
            if (to.Length <= speed * dt)
            {
                h.Goal = null;
                // Unterwegs auf einem Weg wird nicht bei jedem Schritt gemümmelt.
                if (h.Scared <= 0 && (h.Way == null || h.Step >= h.Way.Count)) h.Pause = sim.Rng.Range(1.5f, 5f);
                return;
            }
            var next = h.Position + to * (speed * dt / to.Length);
            if (!Open(sim, next) && !Leaving(sim, h.Position, next)) { h.Goal = null; h.Way = null; h.Pause = 0.5f; return; }
            h.Position = next;
            h.Facing = to;
            h.Moving = true;
        }

        private static Vec2? NextGoal(Simulation sim, Hare h)
        {
            if (h.Field != null)
            {
                float half = h.Field.Type.Size * 0.4f;
                return h.Field.Center + new Vec2(sim.Rng.Range(-half, half), sim.Rng.Range(-half, half));
            }
            if (h.Full > 0) h.Way = null;
            if (h.Way != null && h.Step < h.Way.Count) return h.Way[h.Step++];
            h.Way = null;
            // Oft zieht es sie dorthin, wo es nach Korn riecht: ein Stück des Wegs um Wasser und Fels herum.
            if (h.Full <= 0 && sim.Rng.Chance(Balance.HareCurious))
            {
                h.Way = WayToField(sim, h);
                h.Step = 0;
                if (h.Way != null) return h.Way[h.Step++];
            }
            return h.Position + new Vec2(sim.Rng.Range(-4f, 4f), sim.Rng.Range(-4f, 4f));
        }

        /// <summary>Die nächsten Schritte zum nächstgelegenen erreichbaren Feld oder null.</summary>
        private static List<Vec2> WayToField(Simulation sim, Hare h)
        {
            var fields = sim.Buildings.FindAll(Tempting);
            fields.Sort((a, b) => Vec2.Distance(a.Center, h.Position).CompareTo(Vec2.Distance(b.Center, h.Position)));
            foreach (var field in fields)
            {
                var way = sim.FindWay(h.Position, field.Center);
                if (way == null) continue;
                if (way.Count > Balance.HareLeg) way.RemoveRange(Balance.HareLeg, way.Count - Balance.HareLeg);
                return way;
            }
            return null;
        }

        /// <summary>Jagt einen Hasen ein Stück davon.</summary>
        public void Scare(Simulation sim, Hare h, Vec2 from)
        {
            var away = h.Position - from;
            if (away.Length < 0.01f) away = new Vec2(1, 0);
            h.Field = null;
            h.Scared = 2.5f;
            h.Full = Balance.HareFullSeconds;
            h.Goal = h.Position + away * (5f / away.Length);
        }
    }
}
