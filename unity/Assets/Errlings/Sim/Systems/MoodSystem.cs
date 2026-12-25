namespace Errlings.Sim
{
    /// <summary>Müdigkeit, Langeweile, Nachwirkungen und spontane Ablenkungen.</summary>
    public sealed class MoodSystem
    {
        public void Tick(Simulation sim, Errling e, float dt)
        {
            float hours = dt / Balance.SecondsPerGameHour;
            e.ThreatSeconds = System.Math.Max(0, e.ThreatSeconds - dt);
            e.RumorSeconds = System.Math.Max(0, e.RumorSeconds - dt);
            e.FearSeconds = System.Math.Max(0, e.FearSeconds - dt);
            e.CowedSeconds = System.Math.Max(0, e.CowedSeconds - dt);
            e.AwakeSeconds = System.Math.Max(0, e.AwakeSeconds - dt);
            e.PokeCooldown = System.Math.Max(0, e.PokeCooldown - dt);
            e.ChildSeconds = System.Math.Max(0, e.ChildSeconds - dt);
            e.SinceHit += dt;
            e.RationSeconds = System.Math.Max(0, e.RationSeconds - dt);
            if (e.SinceHit > 15 && e.Health < Errling.MaxHealth) e.Health = System.Math.Min(Errling.MaxHealth, e.Health + dt * 0.5f);
            if (e.Activity != null) return;

            if (sim.Settings.Calm) return;

            bool busy = e.Job.Kind != JobKind.Idle;
            if (busy)
            {
                float strain = e.Job.Kind == JobKind.Mine || e.Job.Kind == JobKind.Lumber ? 1.15f : 1f;
                e.Tiredness += hours * strain;
                e.Monotony += hours;
                if (e.Monotony > Balance.BoredAfterHours) e.ChangeMood(-Balance.BoredomMoodPerHour * hours);
            }
            else
            {
                e.Tiredness += hours * 0.5f;
                e.Monotony = System.Math.Max(0, e.Monotony - hours * 3);
                if (e.Mood < 65) e.ChangeMood(3 * hours);
            }

            bool bedtime = e.AwakeSeconds <= 0 && (e.Tiredness >= Balance.WorkHoursUntilTired ||
                           DayCycle.IsNight(sim.Hour) && e.Tiredness >= Balance.TiredEnoughForNight);
            if (bedtime && e.Job.Kind != JobKind.Fight)
            {
                sim.Emit(SimEventKind.Yawn, e.Position, e.Faction, e.Id);
                sim.Interrupt(e, new SleepActivity());
                return;
            }
            if (busy && e.Job.Kind != JobKind.Fight && !e.IsChild) TryDistract(sim, e, dt);
        }

        private void TryDistract(Simulation sim, Errling e, float dt)
        {
            // Frisch Bedrohte bleiben bei der Sache.
            if (e.ThreatSeconds > 0) return;

            if (e.Trait == Trait.Tierliebhaber)
                foreach (var a in sim.Animals.Animals)
                    if (Vec2.Distance(a.Position, e.Position) < (a.Kind == AnimalKind.Storch ? 4f : 2f) &&
                        sim.Rng.Chance(dt * 0.25f))
                    {
                        sim.Interrupt(e, new WatchAnimalActivity(a));
                        return;
                    }

            // Tratsch: zwei nahe beieinander, mindestens eine Tratschtante.
            if (sim.Rng.Chance(dt * (e.Trait == Trait.Tratschtante ? 0.03f : 0.002f)))
            {
                var other = sim.NearestErrling(e.Faction, e.Position, 2.2f,
                    x => x != e && x.Activity == null && !x.IsChild && x.HeldBy < 0);
                if (other != null)
                {
                    sim.Interrupt(e, new GossipActivity(other, 20f));
                    sim.Interrupt(other, new GossipActivity(e, 20f));
                    sim.Emit(SimEventKind.Gossip, e.Position, e.Faction, e.Id);
                    return;
                }
            }

            float rate = 1f / Balance.DistractionEverySeconds;
            if (e.Trait == Trait.Traeumer) rate *= 2.5f;
            if (e.Trait == Trait.Fleissig) rate *= 0.4f;
            if (e.Mood < 45) rate *= 1.8f;
            if (e.RumorSeconds > 0) rate *= 2f;
            if (sim.Rng.Chance(rate * dt)) sim.Interrupt(e, new DaydreamActivity());
        }
    }
}
