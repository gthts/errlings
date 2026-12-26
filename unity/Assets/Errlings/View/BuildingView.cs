using System.Collections.Generic;
using Errlings.Sim;
using UnityEngine;

namespace Errlings.View
{
    /// <summary>
    /// Gebäude: erst Schemen, der von unten her fest wird; Vorräte links, Erzeugnisse rechts,
    /// Gewitterwolke bei Störungen.
    /// </summary>
    public sealed class BuildingView
    {
        public readonly Building Building;
        public readonly GameObject Root;
        private readonly GameObject _solid, _ghost, _cloud;
        private readonly MeshRenderer _solidRenderer;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly IconSign _label;
        private readonly Transform _labelRoot;
        private readonly Transform _inputs, _outputs, _contents;
        private readonly List<GameObject> _crop = new List<GameObject>();
        private string _inputKey = "", _outputKey = "", _contentKey = "";
        private int _level = 1;
        private Transform _blade;
        private readonly List<Transform> _smoke = new List<Transform>();
        private Vector3 _chimney;
        private float _bladeAngle, _lastTime;

        private readonly int _color;

        public BuildingView(Building b, Transform parent, float groundY, int color)
        {
            Building = b;
            _color = color;
            Root = new GameObject(b.Type.Name);
            Root.transform.SetParent(parent, false);
            Root.transform.localPosition = new Vector3(b.Center.X, groundY, b.Center.Y);
            var mesh = Models.Building(b.Type.Kind, _color, b.Level);
            _solid = MeshBuilder.Spawn("fest", mesh, Root.transform);
            _solidRenderer = _solid.GetComponent<MeshRenderer>();
            _ghost = MeshBuilder.Spawn("schemen", mesh, Root.transform, Style.Ghost);
            var label = new GameObject("schild");
            label.transform.SetParent(Root.transform, false);
            label.AddComponent<Billboard>();
            _label = new IconSign(label.transform, 0.24f);
            label.GetComponent<Billboard>().TextHeight = 0.24f;
            _labelRoot = label.transform;
            _cloud = Sprites.Icon(IconKind.Cloud, Root.transform, 0.9f);
            _cloud.AddComponent<Billboard>();
            _missing = Sprites.Icon(IconKind.Missing, Root.transform, 0.42f);
            _missing.AddComponent<Billboard>();
            _missing.SetActive(false);
            _throw = Sprites.Icon(IconKind.Mud, Root.transform, 0.46f);
            _throw.AddComponent<Billboard>();
            _throw.SetActive(false);
            _inputs = Holder("vorrat", -b.Type.Size * 0.5f - 0.1f);
            _outputs = Holder("ertrag", b.Type.Size * 0.5f + 0.1f);
            _contents = Holder("inhalt", 0);
            if (b.Type.Kind == BuildingKind.Sawmill)
            {
                _blade = MeshBuilder.Spawn("saege", Models.SawBlade, Root.transform).transform;
                _blade.localPosition = new Vector3(0.55f, 0.42f, -0.1f);
            }
            var chimney = b.Type.Kind == BuildingKind.Bakery ? new Vector3(0.75f, 1.3f, 0.3f)
                : b.Type.Kind == BuildingKind.House ? new Vector3(0.45f, 1.45f, 0.2f)
                : b.Type.Kind == BuildingKind.FisherHut ? new Vector3(0f, 1.3f, 0f) : Vector3.zero;
            if (chimney != Vector3.zero)
            {
                _chimney = chimney;
                for (int i = 0; i < 3; i++)
                    _smoke.Add(MeshBuilder.Spawn("rauch", Models.Smoke, Root.transform, Style.Ghost).transform);
            }
            if (b.Type.Kind == BuildingKind.Field)
                for (int x = 0; x < 6; x++)
                for (int z = 0; z < 6; z++)
                {
                    var stalk = MeshBuilder.Spawn("halm", Stalk, Root.transform, Style.Terrain);
                    stalk.transform.localPosition = new Vector3(-0.75f + x * 0.3f, 0.02f, -0.75f + z * 0.3f);
                    stalk.transform.localRotation = Quaternion.Euler(0, (x * 37 + z * 71) % 360, 0);
                    _crop.Add(stalk);
                }
        }

        private static Mesh _stalk;
        private static Mesh Stalk => _stalk != null ? _stalk : _stalk = new MeshBuilder()
            // Ähre: gebogener Halm mit Körnern und Grannen, dazu ein grünes Blatt
            .Tuft(Vector3.zero, 0.022f, 0.34f, Quaternion.Euler(0, 0, 4), new Vector3(0, 0, -22), Style.Grain)
            .Blob(new Vector3(0.015f, 0.27f, 0), new Vector3(0.035f, 0.05f, 0.035f), Style.Grain, 6, 4)
            .Blob(new Vector3(0.03f, 0.33f, 0), new Vector3(0.028f, 0.045f, 0.028f), Style.Grain, 6, 4)
            .Tuft(new Vector3(0.035f, 0.35f, 0), 0.01f, 0.11f, Quaternion.Euler(0, 0, -25), new Vector3(0, 0, -30), Style.Grain)
            .Tuft(Vector3.zero, 0.024f, 0.18f, Quaternion.Euler(20, 0, 35), new Vector3(0, 0, 60), Style.LeafLight)
            .Build();

        private Transform Holder(string name, float x)
        {
            var t = new GameObject(name).transform;
            t.SetParent(Root.transform, false);
            t.localPosition = new Vector3(x, 0, 0);
            return t;
        }

        private float Top => Building.Type.Kind == BuildingKind.TownHall ? 3.3f :
            Building.Type.Kind == BuildingKind.Field || Building.Type.Kind == BuildingKind.LogPile ? 1.1f : 2.1f;

        /// <summary>Lebenszeichen: drehendes Sägeblatt, Rauch bei Betrieb.</summary>
        private void Animate(float time, bool busy)
        {
            float dt = time - _lastTime;
            _lastTime = time;
            if (_blade != null)
            {
                _blade.gameObject.SetActive(Building.IsComplete);
                if (busy) _bladeAngle += dt * 500f;
                _blade.localRotation = Quaternion.Euler(_bladeAngle, 0, 0);
            }
            for (int i = 0; i < _smoke.Count; i++)
            {
                _smoke[i].gameObject.SetActive(busy);
                float u = Mathf.Repeat(time * 0.35f + i / 3f, 1f);
                _smoke[i].localPosition = _chimney + new Vector3(u * u * 0.35f, u * 0.9f, 0);
                _smoke[i].localScale = Vector3.one * (0.5f + u * 1.4f) * (1f - u * u * u);
            }
        }

        private readonly GameObject _missing;
        private GameObject _fence;
        /// <summary>Niemand arbeitet oder baut hier: ein rotes X wippt über dem Haus.</summary>
        public bool Unstaffed;
        private readonly GameObject _throw;
        /// <summary>Besetzter Turm: zeigt, wie schnell die Wache wirft (null = kein Turm oder leer).</summary>
        public IconKind? Throwing;

        /// <summary>Gehört einem Spieler; SecretLayer verbirgt Vertrauliches vor dem anderen (0 = nicht nötig).</summary>
        public bool Own;
        public int SecretLayer;

        public void Update(float time)
        {
            var b = Building;
            if (b.Level != _level)
            {
                _level = b.Level;
                _solid.GetComponent<MeshFilter>().sharedMesh = Models.Building(b.Type.Kind, _color, b.Level);
            }

            bool done = b.IsComplete;
            if (b.Fenced && _fence == null) _fence = MeshBuilder.Spawn("zaun", Models.Fence, Root.transform);
            _ghost.SetActive(!done);
            _solid.SetActive(done || b.Progress > 0.001f);
            float height = done ? 10000f : Root.transform.position.y + Mathf.Lerp(0.05f, Top, b.Progress);
            _solidRenderer.GetPropertyBlock(_block);
            _block.SetFloat("_ClipHeight", height);
            _solidRenderer.SetPropertyBlock(_block);

            string text = "";
            if (!done)
            {
                float minutes = b.EstimatedSecondsLeft / 60f;
                text = Loc.F("{0} % · {1} min", Mathf.FloorToInt(b.Progress * 100), $"{Mathf.Max(0.1f, minutes):0.0}");
                if (!b.HasAllMaterials)
                {
                    text += "\n";
                    foreach (var (good, n) in b.Type.Cost.Items()) text += $"{IconText.Of(good)}{b.Materials[good]}/{n}  ";
                    text = text.TrimEnd();
                }
            }
            else if (b.StuckSeconds >= Balance.StuckCloudSeconds) text = IconText.Replace(b.Problem);
            else if (b.Hares >= Balance.HaresToRuin && Own) text = Loc.T("Kaningos! keine Ernte");
            else if (b.SinceHit < 4f) text = $"{Mathf.CeilToInt(100 * b.Health / b.Type.Health)} %";
            // Angeschlagene Häuser zeigen, was die Reparatur braucht.
            else if (b.IsDamaged && Own)
            {
                text = $"{Mathf.CeilToInt(100 * b.Health / b.Type.Health)} %";
                if (!b.HasRepairMaterials)
                {
                    text += "\n";
                    foreach (var g in Goods.All)
                        if (b.RepairNeed(g) > 0) text += $"{IconText.Of(g)}{b.Materials[g]}/{b.RepairNeed(g)}  ";
                    text = text.TrimEnd();
                }
            }
            // Schule und Turm zeigen ihren Vorrat.
            else if (b.Type.Supplies.Total > 0 && Own)
                foreach (var (good, _) in b.Type.Supplies.Items()) text += $"{IconText.Of(good)}{b.Inputs[good]}  ";
            // Eigene Lager zeigen, wie voll sie sind.
            else if (b.Type.IsStorage && Own)
            {
                text = $"{{Store}} {b.Stored.Total}/{b.Type.StorageCapacity}";
                string full = "";
                if (b.Type.PerGoodCapacity > 0)
                    foreach (var g in Goods.All)
                        if (b.Stored[g] >= b.Type.PerGoodCapacity) full += IconText.Of(g);
                if (full.Length > 0) text += Loc.T("\nvoll: ") + full;
            }
            // Über gegnerischen Häusern steht nichts: Das ist sein Geheimnis.
            if (!Own) text = "";
            text = text.TrimEnd();
            _label.Write(text, b.SinceHit < 4f ? Style.Bad * 0.8f : Style.Ink);
            _labelRoot.localPosition = new Vector3(0, Top + (done ? 0.85f : 0.2f), 0);

            bool cloudy = b.StuckSeconds >= Balance.StuckCloudSeconds && Own;
            _cloud.SetActive(cloudy);
            if (cloudy) _cloud.transform.localPosition = new Vector3(Mathf.Sin(time * 1.3f) * 0.15f, Top + 1.4f, 0);
            _missing.SetActive(Unstaffed);
            if (SecretLayer != 0)
            {
                foreach (var t in _labelRoot.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = SecretLayer;
                _cloud.layer = _missing.layer = SecretLayer;
            }
            _throw.SetActive(Throwing.HasValue);
            if (Throwing.HasValue)
            {
                _throw.GetComponent<MeshRenderer>().sharedMaterial = Sprites.IconMaterial(Throwing.Value, false);
                _throw.transform.localPosition = new Vector3(0, Top + 0.95f, 0);
            }
            if (Unstaffed)
                _missing.transform.localPosition = new Vector3(0, Top + (done ? 0.45f : 0.65f) + Mathf.Sin(Time.time * 1.6f) * 0.1f, 0);
            // Ein Treffer lässt das Haus wackeln.
            Root.transform.localRotation = Quaternion.Euler(0, 0, b.SinceHit < 0.3f ? Mathf.Sin(b.SinceHit * 60f) * 2.5f : 0);

            // Wohnhäuser rauchen immer, Werkstätten nur beim Arbeiten.
            Animate(time, done && (b.Type.Kind == BuildingKind.House || b.Production >= 0));

            var recipe = b.Type.Recipe;
            if (done && recipe == null && _inputKey.Length > 0) Stack(_inputs, new GoodsBag(), ref _inputKey);
            if (recipe != null && done)
            {
                Stack(_inputs, b.Inputs, ref _inputKey);
                Stack(_outputs, b.Outputs, ref _outputKey);
            }
            if (!done) Stack(_inputs, b.Materials, ref _inputKey);
            if (b.Type.IsStorage && done) Stack(_contents, b.Stored, ref _contentKey, storage: true);
            if (_crop.Count > 0) UpdateCrop();
        }

        private void UpdateCrop()
        {
            var b = Building;
            float growth = b.IsComplete ? (b.Production >= 0 ? b.Production : b.Outputs.Total > 0 ? 1f : 0.12f) : 0f;
            for (int i = 0; i < _crop.Count; i++)
            {
                _crop[i].SetActive(b.IsComplete);
                _crop[i].transform.localScale = new Vector3(1, 0.2f + growth * (0.85f + (i % 5) * 0.06f), 1);
            }
        }

        /// <summary>Kleine Stapel mit Zahl; bei Lagern liegen sie auf und neben dem Gebäude.</summary>
        private void Stack(Transform holder, GoodsBag bag, ref string shownKey, bool storage = false)
        {
            string key = "";
            foreach (var (good, n) in bag.Items()) key += $"{(int)good}:{n};";
            if (key == shownKey) return;
            shownKey = key;
            foreach (Transform child in holder) Object.Destroy(child.gameObject);
            int row = 0;
            var type = Building.Type;
            foreach (var (good, n) in bag.Items())
            {
                if (storage)
                {
                    bool pile = type.Kind == BuildingKind.LogPile;
                    int shown = Mathf.Min(pile ? n : Mathf.CeilToInt(n / 4f), pile ? 24 : 6);
                    for (int i = 0; i < shown; i++)
                    {
                        var c = MeshBuilder.Spawn("ware", Models.Cargo(good), holder);
                        c.transform.localPosition = pile
                            ? new Vector3(-0.42f + (i % 6 / 3) * 0.8f, (i / 6) * 0.11f, -0.35f + (i % 3) * 0.33f)
                            : new Vector3(-type.Size * 0.5f + 0.2f + row * 0.32f, i * 0.09f, -type.Size * 0.5f - 0.05f);
                        if (pile) c.transform.localRotation = Quaternion.Euler(0, 90, 0);
                    }
                }
                else
                {
                    for (int i = 0; i < Mathf.Min(n, 8); i++)
                    {
                        var c = MeshBuilder.Spawn("ware", Models.Cargo(good), holder);
                        c.transform.localPosition = new Vector3(0, 0.25f + i * 0.11f, -0.4f + row * 0.45f);
                        c.transform.localScale = Vector3.one * 0.8f;
                    }
                    // Auf Baustellen nennt schon das Bauschild die Mengen.
                    if (!Building.IsComplete || !Own) { row++; continue; }
                    var tag = new GameObject("zahl");
                    tag.transform.SetParent(holder, false);
                    // Über Dachhöhe, sonst schneidet das Schild ins Haus.
                    tag.transform.localPosition = new Vector3(0, Top + 0.15f + row * 0.4f, -0.4f + row * 0.45f);
                    tag.AddComponent<Billboard>();
                    int limit = holder == _outputs ? type.OutputCapacity : type.InputCapacity;
                    new IconSign(tag.transform, 0.22f).Write($"{n}/{limit} {IconText.Of(good)}", Style.Ink);
                    tag.GetComponent<Billboard>().TextHeight = 0.22f;
                    // Zu zweit am Brett sieht nur der Besitzer die Mengen.
                    if (SecretLayer != 0)
                        foreach (var t in tag.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = SecretLayer;
                }
                row++;
            }
        }
    }
}
