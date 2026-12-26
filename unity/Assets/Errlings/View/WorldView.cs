using System.Collections.Generic;
using Errlings.Sim;
using UnityEngine;

namespace Errlings.View
{
    /// <summary>Hält die Darstellung mit dem Zustand der Simulation in Deckung.</summary>
    public sealed class WorldView
    {
        private sealed class NodeView
        {
            public GameObject Go;
            public MeshFilter Mesh;
            public bool Stump;
        }

        private sealed class AnimalView
        {
            public GameObject Go;
            public Transform WingL, WingR;
        }

        private sealed class Projectile
        {
            public GameObject Go;
            public Vector3 From, To;
            public float T;
        }

        private sealed class Puff
        {
            public GameObject Go;
            public float Age, Life, Rise, Size;
        }

        private readonly Simulation _sim;
        public readonly GameObject Root;
        public readonly TerrainView Terrain;
        private readonly Dictionary<ResourceNode, NodeView> _nodes = new Dictionary<ResourceNode, NodeView>();
        private readonly Dictionary<Building, BuildingView> _buildings = new Dictionary<Building, BuildingView>();
        private readonly Dictionary<Errling, ErrlingView> _errlings = new Dictionary<Errling, ErrlingView>();
        private readonly Dictionary<Animal, AnimalView> _animals = new Dictionary<Animal, AnimalView>();
        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly List<Puff> _puffs = new List<Puff>();
        /// <summary>Wasserfelder mit Wasser ringsum; nur dort springen Fische.</summary>
        private readonly List<Vec2> _openWater = new List<Vec2>();
        private float _fishTimer = 1f;
        /// <summary>Ein Fisch ist ins Wasser geklatscht (für den Ton).</summary>
        public System.Action<Vec2> Splashed;
        private readonly List<(Building from, Building to, GameObject go, bool flows)> _ropes =
            new List<(Building, Building, GameObject, bool)>();
        private static readonly Color IdleRope = new Color(0.56f, 0.56f, 0.58f);
        /// <summary>Lieferfäden, die nichts bewirken und darum grau liegen (für Tests).</summary>
        public int GreyRopes => _ropes.FindAll(r => !r.flows).Count;
        private readonly Mesh _disc;
        private float _ropeTimer;
        private readonly List<object> _gone = new List<object>();
        /// <summary>Schwebende Positionen der gehaltenen Errlinge je Spieler.</summary>
        public readonly Vector3?[] HeldPositions = new Vector3?[4];

        /// <summary>Ebene der ganzen Welt, wenn jeder Spieler seine eigene hat (0 = gemeinsam).</summary>
        public int Layer;
        /// <summary>
        /// Spieler gegen Spieler: Ebene je Partei für alles, was nur ihr Spieler sehen darf. Sonst null,
        /// dann gehört Partei 0 den Spielern.
        /// </summary>
        public int[] Secret;
        private readonly List<Transform> _all = new List<Transform>();
        private bool Owned(int faction) => faction == 0 || Secret != null;
        private int SecretLayer(int faction) => Secret == null ? 0 : Secret[faction];

        private static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        public WorldView(Simulation sim)
        {
            _sim = sim;
            Root = new GameObject("Welt");
            Terrain = new TerrainView(sim.Map, Root.transform);
            var disc = new MeshBuilder().Cylinder(Vector3.zero, 0.17f, 0.17f, 0.004f, new Color(0.3f, 0.25f, 0.35f, 0.7f), 10);
            _disc = disc.Build("disc");
            for (int x = 1; x < sim.Map.Width - 1; x++)
            for (int y = 1; y < sim.Map.Height - 1; y++)
            {
                bool open = true;
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    open &= sim.Map[new Cell(x + dx, y + dy)].Terrain == TerrainKind.Water;
                if (open) _openWater.Add(new Cell(x, y).Center);
            }
        }

        public void Destroy() => Object.Destroy(Root);

        public float ViewHeight(Vec2 p) => Terrain.HeightAt(p.X, p.Y);

        public void Update(float dt)
        {
            Shader.SetGlobalFloat("_Night", DayCycle.Darkness(_sim.Hour));
            UpdateNodes();
            UpdateBuildings();
            UpdateErrlings(dt);
            UpdateMarks();
            UpdateAnimals();
            UpdateHares();
            UpdateEffects(dt);
            UpdateFish(dt);
            _ropeTimer -= dt;
            if (_ropeTimer <= 0) { _ropeTimer = 0.5f; UpdateRopes(); }
            if (Layer == 0) return;
            Root.GetComponentsInChildren(true, _all);
            foreach (var t in _all) t.gameObject.layer = Layer;
        }

        /// <summary>Höhe der Turmplattform, auf der die Wache steht.</summary>
        private const float TowerDeck = 2.3f;
        private readonly Dictionary<RaidMark, GameObject> _marks = new Dictionary<RaidMark, GameObject>();

        /// <summary>Raufmarken der Spieler als Fähnchen mit Ring am Boden, die der Gegner nur als Fähnchen.</summary>
        private void UpdateMarks()
        {
            foreach (var m in _sim.Marks)
            {
                if (_marks.ContainsKey(m)) continue;
                var go = new GameObject("raufmarke");
                go.transform.SetParent(Root.transform, false);
                go.transform.localPosition = Terrain.World(m.Position);
                var flag = Sprites.Icon(Owned(m.Faction) ? IconKind.Flag : IconKind.FoeFlag, go.transform, 0.9f);
                flag.transform.localPosition = new Vector3(0.22f, 0.45f, 0);
                flag.AddComponent<Billboard>();
                if (Owned(m.Faction))
                {
                    // Der Umkreis als gepunktete Linie, die dem Gelände folgt.
                    for (int i = 0; i < 28; i++)
                    {
                        float angle = i * Mathf.PI * 2f / 28;
                        var at = m.Position + new Vec2(Mathf.Cos(angle), Mathf.Sin(angle)) * RaidMark.Radius;
                        if (!_sim.Map.InBounds(at.ToCell())) continue;
                        var dot = Sprites.Icon(IconKind.Dot, go.transform, 0.22f);
                        dot.transform.localPosition = Terrain.World(at) - go.transform.localPosition + Vector3.up * 0.08f;
                        dot.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    }
                }
                if (Secret != null) SetLayer(go, SecretLayer(m.Faction));
                _marks[m] = go;
            }
            List<RaidMark> gone = null;
            foreach (var pair in _marks)
                if (pair.Key.Removed) (gone ?? (gone = new List<RaidMark>())).Add(pair.Key);
            if (gone == null) return;
            foreach (var m in gone) { Object.Destroy(_marks[m]); _marks.Remove(m); }
        }

        private void UpdateNodes()
        {
            foreach (var n in _sim.Map.Nodes)
            {
                if (!_nodes.TryGetValue(n, out var v))
                {
                    int variant = (int)(n.Variant * 2.999f);
                    var mesh = n.Kind == NodeKind.Tree ? Models.Tree(variant) : Models.Rock(variant);
                    var go = MeshBuilder.Spawn(n.Kind.ToString(), mesh, Root.transform,
                        n.Kind == NodeKind.Tree ? Style.Foliage : null);
                    go.transform.localPosition = Terrain.World(n.Cell.Center);
                    go.transform.localRotation = Quaternion.Euler(0, n.Variant * 360f, 0);
                    go.transform.localScale = Vector3.one * (0.85f + Mathf.Repeat(n.Variant * 7f, 0.4f));
                    _nodes[n] = v = new NodeView { Go = go, Mesh = go.GetComponent<MeshFilter>() };
                }
                if (n.Kind != NodeKind.Tree) continue;
                bool stump = n.Growth < 0.5f;
                if (stump != v.Stump)
                {
                    v.Stump = stump;
                    v.Mesh.sharedMesh = stump ? Models.Stump : Models.Tree((int)(n.Variant * 2.999f));
                }
            }
            if (_nodes.Count > _sim.Map.Nodes.Count)
            {
                var alive = new HashSet<ResourceNode>(_sim.Map.Nodes);
                foreach (var pair in _nodes)
                    if (!alive.Contains(pair.Key)) _gone.Add(pair.Key);
                foreach (ResourceNode n in _gone) { Object.Destroy(_nodes[n].Go); _nodes.Remove(n); }
                _gone.Clear();
            }
        }

        /// <summary>Eigene Baustellen ohne Bauleute und eigene Werkstätten ohne Arbeiter.</summary>
        private bool Unstaffed(Building b)
        {
            if (!Owned(b.Faction) || b.IsComplete && b.Type.MaxWorkers == 0) return false;
            foreach (var e in _sim.Errlings)
                if (!e.Gone && e.Job.Building == b &&
                    (e.Job.Kind == JobKind.Build || e.Job.Kind == JobKind.Workshop || e.Job.Kind == JobKind.Train ||
                     e.Job.Kind == JobKind.Guard)) return false;
            return true;
        }

        private void UpdateBuildings()
        {
            foreach (var b in _sim.Buildings)
            {
                if (!_buildings.TryGetValue(b, out var v))
                    _buildings[b] = v = new BuildingView(b, Root.transform, ViewHeight(b.Center), _sim.ColorOf(b.Faction));
                v.Own = Owned(b.Faction);
                v.SecretLayer = SecretLayer(b.Faction);
                v.Unstaffed = Unstaffed(b);
                var guard = b.Type.Kind == BuildingKind.Watchtower ? _sim.Errlings.Find(e => e.InTower && e.Job.Building == b) : null;
                v.Throwing = guard == null ? (IconKind?)null : guard.IsFighter ? IconKind.MudFast : IconKind.Mud;
                v.Update(_sim.Time);
            }
            foreach (var pair in _buildings)
                if (pair.Key.Destroyed) _gone.Add(pair.Key);
            foreach (Building b in _gone) { Object.Destroy(_buildings[b].Root); _buildings.Remove(b); }
            _gone.Clear();
        }

        private void UpdateErrlings(float dt)
        {
            foreach (var e in _sim.Errlings)
            {
                if (!_errlings.TryGetValue(e, out var v)) _errlings[e] = v = new ErrlingView(e, Root.transform, _disc, _sim.ColorOf(e.Faction));
                var held = e.HeldBy >= 0 && e.HeldBy < HeldPositions.Length ? HeldPositions[e.HeldBy] : null;
                // Die Turmwache steht oben auf der Plattform.
                v.Lookout = e.InTower && !held.HasValue ? Terrain.World(e.Job.Building.Center) + Vector3.up * TowerDeck : (Vector3?)null;
                v.Own = Owned(e.Faction);
                v.SecretLayer = SecretLayer(e.Faction);
                v.Wary = Owned(e.Faction) && e.IsWary(_sim.Time);
                var trouble = v.Own ? _sim.ComplaintOf(e) : null;
                v.Trouble = trouble == null ? (IconKind?)null
                    : trouble == Loc.T("Ohne Proviant: halbe Kraft") ? IconKind.Bread
                    : trouble == Loc.T("Kein Platz im Lager") || trouble == Loc.T("Zu wenig Waren für die Karawane")
                        ? IconKind.Store : IconKind.Alarm;
                // Gegeneinander sieht man beide Trupps, sonst nur den des Computers.
                v.Attacking = e.Job is FightJob && !held.HasValue && (e.Faction != 0 || Secret != null)
                    ? (e.Faction == 0 ? IconKind.RaiderBlue : IconKind.Raider) : (IconKind?)null;
                v.Update(ViewHeight(e.Position), held, dt);
            }
            foreach (var pair in _errlings)
                if (pair.Key.Gone) _gone.Add(pair.Key);
            foreach (Errling e in _gone) { Object.Destroy(_errlings[e].Root); _errlings.Remove(e); }
            _gone.Clear();
        }

        public void Tickle(int errlingId)
        {
            foreach (var pair in _errlings)
                if (pair.Key.Id == errlingId) pair.Value.Tickle = 0.9f;
        }

        public void Flinch(int errlingId)
        {
            foreach (var pair in _errlings)
                if (pair.Key.Id == errlingId) pair.Value.Flinch = 0.8f;
        }

        private void UpdateAnimals()
        {
            foreach (var a in _sim.Animals.Animals)
            {
                if (!_animals.TryGetValue(a, out var v))
                {
                    bool stork = a.Kind == AnimalKind.Storch;
                    var go = stork ? MeshBuilder.Spawn("storch", Models.StorkBody, Root.transform) : new GameObject("falter");
                    go.transform.SetParent(Root.transform, false);
                    var wing = stork ? Models.StorkWing : Models.ButterflyWing;
                    var l = MeshBuilder.Spawn("fluegelL", wing, go.transform).transform;
                    var r = MeshBuilder.Spawn("fluegelR", wing, go.transform).transform;
                    l.localScale = new Vector3(-1, 1, 1);
                    _animals[a] = v = new AnimalView { Go = go, WingL = l, WingR = r };
                }
                bool big = a.Kind == AnimalKind.Storch;
                float height = big ? 2.6f : 0.7f + Mathf.Sin(a.Life * 5f) * 0.15f;
                v.Go.transform.localPosition = new Vector3(a.Position.X, height, a.Position.Y);
                if (a.Velocity.Length > 0.01f)
                    v.Go.transform.localRotation = Quaternion.LookRotation(new Vector3(a.Velocity.X, 0, a.Velocity.Y));
                float flap = Mathf.Sin(a.Life * (big ? 6f : 24f)) * (big ? 28f : 55f);
                v.WingL.localRotation = Quaternion.Euler(0, 0, -flap);
                v.WingR.localRotation = Quaternion.Euler(0, 0, flap);
            }
            foreach (var pair in _animals)
                if (pair.Key.Gone) _gone.Add(pair.Key);
            foreach (Animal a in _gone) { Object.Destroy(_animals[a].Go); _animals.Remove(a); }
            _gone.Clear();
        }

        private readonly Dictionary<Hare, Transform> _hares = new Dictionary<Hare, Transform>();
        private readonly List<Hare> _goneHares = new List<Hare>();

        private void UpdateHares()
        {
            foreach (var h in _sim.Hares.Hares)
            {
                if (!_hares.TryGetValue(h, out var t))
                    _hares[h] = t = MeshBuilder.Spawn("hase", Models.Hare, Root.transform).transform;
                float phase = Time.time + h.Id * 1.7f;
                var at = Terrain.World(h.Position);
                // Hoppeln beim Laufen, sonst mümmeln.
                if (h.Moving) at.y += Mathf.Abs(Mathf.Sin(phase * (h.Fleeing ? 11f : 5.5f))) * (h.Fleeing ? 0.3f : 0.16f);
                t.localPosition = at;
                float nod = h.Moving ? 0 : Mathf.Max(0, Mathf.Sin(phase * 1.3f)) * (24f + Mathf.Sin(phase * 17f) * 5f);
                t.localRotation = Quaternion.LookRotation(new Vector3(h.Facing.X, 0, h.Facing.Y)) * Quaternion.Euler(nod, 0, 0);
            }
            foreach (var pair in _hares)
                if (pair.Key.Gone) _goneHares.Add(pair.Key);
            foreach (var h in _goneHares) { Object.Destroy(_hares[h].gameObject); _hares.Remove(h); }
            _goneHares.Clear();
        }

        // ---- Effekte ------------------------------------------------------------

        public void Throw(Vec2 from, Vec2 to)
        {
            var go = MeshBuilder.Spawn("matsch", Models.Cargo(Good.Stone), Root.transform);
            go.transform.localScale = Vector3.one * 0.6f;
            _projectiles.Add(new Projectile { Go = go, From = Terrain.World(from) + Vector3.up * 0.4f, To = Terrain.World(to) + Vector3.up * 0.3f });
        }

        public void ShowIcon(IconKind icon, Vec2 at, float height, float size, float life = 1.6f, int layer = 0)
        {
            var go = Sprites.Icon(icon, Root.transform, size);
            if (layer != 0) SetLayer(go, layer);
            go.AddComponent<Billboard>();
            go.transform.localPosition = Terrain.World(at) + Vector3.up * height;
            _puffs.Add(new Puff { Go = go, Life = life, Rise = 0.5f, Size = size });
        }

        /// <summary>Staubwölkchen.</summary>
        public void Dust(Vec2 at, int count, float spread)
        {
            for (int i = 0; i < count; i++)
            {
                var go = MeshBuilder.Spawn("staub", Models.Cargo(Good.Gold), Root.transform, Style.Ghost);
                go.transform.localPosition = Terrain.World(at) +
                    new Vector3(Random.Range(-spread, spread), Random.Range(0.1f, 0.6f), Random.Range(-spread, spread));
                _puffs.Add(new Puff { Go = go, Life = Random.Range(0.5f, 1.1f), Rise = 0.7f, Size = Random.Range(1f, 2.6f) });
            }
        }

        private void UpdateEffects(float dt)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var p = _projectiles[i];
                p.T += dt * 3f;
                if (p.T >= 1f) { Object.Destroy(p.Go); _projectiles.RemoveAt(i); continue; }
                p.Go.transform.localPosition = Vector3.Lerp(p.From, p.To, p.T) + Vector3.up * Mathf.Sin(p.T * Mathf.PI) * 0.8f;
            }
            for (int i = _puffs.Count - 1; i >= 0; i--)
            {
                var p = _puffs[i];
                p.Age += dt;
                if (p.Age >= p.Life) { Object.Destroy(p.Go); _puffs.RemoveAt(i); continue; }
                p.Go.transform.localPosition += Vector3.up * p.Rise * dt;
                p.Go.transform.localScale = Vector3.one * p.Size * (1f - Mathf.Pow(p.Age / p.Life, 3f));
            }
        }

        private sealed class Jump
        {
            public GameObject Go;
            public Vec2 From, To;
            public float T;
        }

        private readonly List<Jump> _jumps = new List<Jump>();

        /// <summary>Ab und zu springt irgendwo ein Fisch; je mehr Wasser, desto öfter.</summary>
        private void UpdateFish(float dt)
        {
            if (dt > 0 && _openWater.Count > 0 && (_fishTimer -= dt) <= 0)
            {
                _fishTimer = Mathf.Clamp(150f / _openWater.Count, 0.35f, 4f) * Random.Range(0.6f, 1.6f);
                Leap(_openWater[Random.Range(0, _openWater.Count)]);
            }
            for (int i = _jumps.Count - 1; i >= 0; i--)
            {
                var j = _jumps[i];
                j.T += dt / 0.8f;
                if (j.T >= 1f)
                {
                    Spray(j.To);
                    Splashed?.Invoke(j.To);
                    Object.Destroy(j.Go);
                    _jumps.RemoveAt(i);
                    continue;
                }
                var a = new Vector3(j.From.X, 0, j.From.Y);
                var b = new Vector3(j.To.X, 0, j.To.Y);
                j.Go.transform.localPosition = Vector3.Lerp(a, b, j.T) + Vector3.up * (Mathf.Sin(j.T * Mathf.PI) * 0.8f);
                // Die Nase folgt der Flugbahn: erst steil hinauf, dann kopfüber hinein.
                var heading = (b - a) + Vector3.up * (Mathf.Cos(j.T * Mathf.PI) * Mathf.PI * 0.8f);
                j.Go.transform.localRotation = Quaternion.LookRotation(heading);
            }
        }

        public void Leap(Vec2 from)
        {
            float angle = Random.Range(0f, Mathf.PI * 2);
            var to = from + new Vec2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.8f;
            var go = MeshBuilder.Spawn("fisch", Models.Fish, Root.transform);
            go.transform.localPosition = new Vector3(from.X, 0, from.Y);
            go.transform.localScale = Vector3.one * 1.4f;
            _jumps.Add(new Jump { Go = go, From = from, To = to });
            Spray(from);
        }

        private void Spray(Vec2 at)
        {
            for (int i = 0; i < 5; i++)
            {
                var go = MeshBuilder.Spawn("gischt", Models.Smoke, Root.transform, Style.Ghost);
                go.transform.localPosition = new Vector3(at.X + Random.Range(-0.25f, 0.25f), 0.05f, at.Y + Random.Range(-0.25f, 0.25f));
                _puffs.Add(new Puff { Go = go, Life = Random.Range(0.3f, 0.6f), Rise = 0.4f, Size = Random.Range(0.5f, 1.1f) });
            }
        }

        /// <summary>Lieferfäden als gestrichelte Linien zwischen Gebäuden.</summary>
        private void UpdateRopes()
        {
            for (int i = _ropes.Count - 1; i >= 0; i--)
            {
                var (from, to, go, flows) = _ropes[i];
                if (!from.Destroyed && !to.Destroyed && from.DeliveryTarget == to && from.Feeds(to) == flows) continue;
                Object.Destroy(go);
                _ropes.RemoveAt(i);
            }
            foreach (var from in _sim.Buildings)
            {
                var to = from.DeliveryTarget;
                if (to == null || to.Destroyed || !Owned(from.Faction) || _ropes.Exists(r => r.from == from && r.to == to)) continue;
                bool flows = from.Feeds(to);
                var rope = Rope(Terrain.World(from.Door), Terrain.World(to.Door), flows ? (Color?)null : IdleRope);
                if (Secret != null) SetLayer(rope, SecretLayer(from.Faction));
                _ropes.Add((from, to, rope, flows));
            }
        }

        public GameObject Rope(Vector3 a, Vector3 b, Color? color = null)
        {
            var mesh = new MeshBuilder();
            float length = Vector3.Distance(a, b);
            float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
            for (float d = 0.2f; d < length; d += 0.5f)
            {
                var p = Vector3.Lerp(a, b, d / length);
                p.y = Terrain.HeightAt(p.x, p.z) + 0.09f;
                mesh.Box(p, new Vector3(0.08f, 0.05f, 0.28f), color ?? Style.RoofViolet, yaw);
            }
            return MeshBuilder.Spawn("faden", mesh.Build(), Root.transform);
        }
    }
}
