using Errlings.Sim;
using UnityEngine;

namespace Errlings.View
{
    /// <summary>
    /// Darstellung eines Errlings. Die Frisur ist zugleich Stimmungsbarometer: aufrecht und frischgrün
    /// bei guter Laune, gelb, wenn es ihm schlecht geht.
    /// </summary>
    public sealed class ErrlingView
    {
        public readonly Errling Errling;
        public readonly GameObject Root;
        private readonly Transform _body, _hair, _footL, _footR, _armL, _armR, _tool, _cargo, _cart, _bubble, _shadow;
        private readonly MeshFilter _bodyMesh, _hairMesh, _toolMesh, _cargoMesh;
        private readonly MeshRenderer _bubbleRenderer;
        private float _phase;
        /// <summary>Ausgeworfene Angel, erst beim ersten Angeln angelegt.</summary>
        private Transform _angle, _line, _bobber;
        private Vector3 _position;
        private float _yaw;
        private IconKind? _emote;
        /// <summary>Sekunden seit dem letzten Kitzeln (für das Schütteln).</summary>
        public float Tickle;
        public bool Own;
        /// <summary>Ebene, auf der nur der Besitzer Hinweise sieht (0 = alle).</summary>
        public int SecretLayer;
        /// <summary>Woran es gerade hakt (Lager, Proviant ...) oder null.</summary>
        public IconKind? Trouble;
        /// <summary>Standplatz auf dem Turm oder null.</summary>
        public Vector3? Lookout;
        private bool _fighter;
        private bool _closed;

        private readonly int _color;

        public ErrlingView(Errling e, Transform parent, Mesh disc, int color)
        {
            Errling = e;
            _color = color;
            Root = new GameObject("Errling " + e.Name);
            Root.transform.SetParent(parent, false);
            _shadow = MeshBuilder.Spawn("schatten", disc, Root.transform, Style.Ghost).transform;
            _body = new GameObject("rumpf").transform;
            _body.SetParent(Root.transform, false);
            var torso = MeshBuilder.Spawn("kopf", Models.ErrlingBody(_color, e.IsFighter), _body);
            _bodyMesh = torso.GetComponent<MeshFilter>();
            var hair = MeshBuilder.Spawn("haar", Models.Hair(false), _body);
            _hair = hair.transform;
            _hair.localPosition = new Vector3(0, 0.53f, 0);
            _hairMesh = hair.GetComponent<MeshFilter>();
            _footL = MeshBuilder.Spawn("fussL", Models.Foot, Root.transform).transform;
            _footR = MeshBuilder.Spawn("fussR", Models.Foot, Root.transform).transform;
            _armL = MeshBuilder.Spawn("armL", Models.Arm, _body).transform;
            _armR = MeshBuilder.Spawn("armR", Models.Arm, _body).transform;
            _armL.localPosition = new Vector3(-0.14f, 0.27f, 0);
            _armR.localPosition = new Vector3(0.14f, 0.27f, 0);
            var tool = MeshBuilder.Spawn("werkzeug", Models.Tool(JobKind.Lumber), _armR);
            _tool = tool.transform;
            _tool.localPosition = new Vector3(0, -0.12f, 0.02f);
            _toolMesh = tool.GetComponent<MeshFilter>();
            var cargo = MeshBuilder.Spawn("last", Models.Cargo(Good.Log), _body);
            _cargo = cargo.transform;
            _cargo.localPosition = new Vector3(0, 0.68f, 0);
            _cargoMesh = cargo.GetComponent<MeshFilter>();
            _cart = MeshBuilder.Spawn("wagen", Models.Cart, Root.transform).transform;
            _cart.localPosition = new Vector3(0, 0, -0.45f);
            var bubble = Sprites.Icon(IconKind.Sleep, Root.transform, 0.34f);
            bubble.AddComponent<Billboard>();
            _bubble = bubble.transform;
            _bubbleRenderer = bubble.GetComponent<MeshRenderer>();
            _phase = e.Id * 1.7f;
            _fighter = e.IsFighter;
        }

        /// <summary>Pfeil über einem Angreifer, auch durch Bäume und Häuser zu sehen; null = keiner (setzt die Welt).</summary>
        public IconKind? Attacking;
        private GameObject _pin;
        private IconKind? _pinned;

        private void UpdatePin()
        {
            if (Attacking != _pinned)
            {
                _pinned = Attacking;
                if (_pin != null) Object.Destroy(_pin);
                _pin = null;
                if (Attacking.HasValue)
                {
                    _pin = Sprites.Icon(Attacking.Value, Root.transform, 0.52f, true);
                    _pin.AddComponent<Billboard>();
                }
            }
            if (_pin != null) _pin.transform.localPosition = new Vector3(0, 1.3f + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.1f, 0);
        }

        /// <summary>Restzeit des Zusammenzuckens nach einer Drohung.</summary>
        public float Flinch;

        /// <summary>Ihm wurde schon zweimal gedroht (setzt die Welt).</summary>
        public bool Wary;

        /// <param name="groundY">Geländehöhe an der Zielposition.</param>
        /// <param name="held">Schwebende Position am Cursor oder null.</param>
        public void Update(float groundY, Vector3? held, float dt)
        {
            var e = Errling;
            var target = new Vector3(e.Position.X, groundY, e.Position.Y);
            if (held.HasValue) target = held.Value + Vector3.down * 0.3f;
            else if (Lookout.HasValue) target = Lookout.Value;
            _position = _position == Vector3.zero || (target - _position).sqrMagnitude > 4f
                ? target : Vector3.Lerp(_position, target, 1f - Mathf.Exp(-16f * dt));
            Root.transform.localPosition = _position;

            // Wer schläft, macht die Augen zu; in der Hand sind sie wieder offen.
            bool closed = e.IsAsleep && !held.HasValue;
            if (e.IsFighter != _fighter || closed != _closed)
            {
                _fighter = e.IsFighter;
                _closed = closed;
                _bodyMesh.sharedMesh = Models.ErrlingBody(_color, _fighter, _closed);
            }

            float speed = e.Moving ? 11f : e.Working ? 8f : 2f;
            _phase += dt * speed * (e.Mood < 35 ? 0.7f : 1f);
            float s = Mathf.Sin(_phase);
            Tickle = Mathf.Max(0, Tickle - dt);

            if (e.Facing.Length > 0.001f)
                _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(e.Facing.X, e.Facing.Y) * Mathf.Rad2Deg, 1f - Mathf.Exp(-10f * dt));
            Root.transform.localRotation = Quaternion.Euler(0, _yaw, 0);

            var bodyPos = Vector3.zero;
            var bodyRot = Quaternion.identity;
            float armL = 8f, armR = -8f, swingL = 0f, swingR = 0f;
            var footL = new Vector3(-0.065f, 0, 0);
            var footR = new Vector3(0.065f, 0, 0);
            bool asleep = e.IsAsleep && !held.HasValue;

            if (held.HasValue)
            {
                bodyRot = Quaternion.Euler(0, 0, Mathf.Sin(_phase * 3f) * 7f);
                footL.y = Mathf.Max(0, Mathf.Sin(_phase * 5)) * 0.06f - 0.03f;
                footR.y = Mathf.Max(0, -Mathf.Sin(_phase * 5)) * 0.06f - 0.03f;
                armL = -130f; armR = 130f;
            }
            else if (asleep)
            {
                bodyRot = Quaternion.Euler(-82f, 0, 0);
                bodyPos = new Vector3(0, 0.12f, 0.2f);
                footL.z = footR.z = 0.28f;
            }
            else if (e.Moving)
            {
                bodyPos.y = Mathf.Abs(s) * 0.055f;
                bodyRot = Quaternion.Euler(6f, 0, s * 6f);
                footL = new Vector3(-0.065f, Mathf.Max(0, s) * 0.07f, s * 0.09f);
                footR = new Vector3(0.065f, Mathf.Max(0, -s) * 0.07f, -s * 0.09f);
                swingL = s * 45f; swingR = -s * 45f;
            }
            else if (e.Working && e.Job is FishJob)
            {
                // Ruhig dastehen, beide Hände an der Rute, ab und zu ein Zupfen.
                swingL = swingR = -55f - 6f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(_phase * 0.19f)), 8f);
                armL = 22f; armR = -22f;
                bodyRot = Quaternion.Euler(-4f + Mathf.Sin(_phase * 0.12f) * 2f, 0, 0);
            }
            else if (e.Working)
            {
                float hit = Mathf.Pow(Mathf.Abs(Mathf.Sin(_phase * 0.6f)), 3f);
                swingR = -20f - 110f * hit;
                swingL = -25f;
                bodyRot = Quaternion.Euler(16f * (1f - hit), 0, 0);
                bodyPos.y = hit * 0.03f;
            }
            else
            {
                bodyPos.y = s * 0.008f;
                if (e.Activity is GossipActivity) bodyRot = Quaternion.Euler(0, 0, Mathf.Sin(_phase * 3) * 8f);
                if (e.Activity is DaydreamActivity) { bodyRot = Quaternion.Euler(-14f, 0, s * 5f); armL = 30; armR = -30; }
            }
            // Die Feldwache breitet die Arme aus.
            if (!held.HasValue && e.Activity == null && e.Job is FieldGuardJob guard && guard.OnDuty)
            {
                armL = -95f - s * 12f; armR = 95f - s * 12f;
                swingL = swingR = 0f;
            }
            if (e.Activity is PanicActivity) { armL = -140f + s * 20; armR = 140f - s * 20; bodyPos.x = Mathf.Sin(_phase * 9) * 0.015f; }
            if (Tickle > 0)
            {
                bodyRot *= Quaternion.Euler(0, 0, Mathf.Sin(Tickle * 40f) * 16f * Tickle);
                bodyPos.y += Mathf.Abs(Mathf.Sin(Tickle * 14f)) * 0.08f;
                armL = -100; armR = 100;
            }

            // Bedroht: ducken, Arme hoch, schlottern.
            if (Flinch > 0)
            {
                Flinch = Mathf.Max(0, Flinch - dt);
                float fear = Flinch / 0.8f;
                bodyPos.x += Mathf.Sin(Time.time * 55f) * 0.05f * fear;
                bodyPos.y -= 0.09f * fear;
                bodyRot *= Quaternion.Euler(24f * fear, 0, 0);
                armL = -150; armR = 150;
            }

            // Ein Treffer: zusammenzucken und wackeln.
            if (e.SinceHit < 0.35f)
            {
                float jolt = 1f - e.SinceHit / 0.35f;
                bodyPos.x += Mathf.Sin(e.SinceHit * 70f) * 0.07f * jolt;
                bodyRot *= Quaternion.Euler(-28f * jolt, 0, 0);
            }

            // Verschreckt: Noch eine Drohung, und er läuft weg. Bis dahin zittert er.
            if (Wary && !asleep && !held.HasValue) bodyPos.x += Mathf.Sin(_phase * 3f + Time.time * 38f) * 0.012f;

            float size = e.IsChild ? 0.66f : 1f;
            Root.transform.localScale = Vector3.one * size * 1.15f;
            _body.localPosition = bodyPos;
            _body.localRotation = bodyRot;
            _footL.localPosition = footL;
            _footR.localPosition = footR;
            _armL.localRotation = Quaternion.Euler(swingL, 0, armL);
            _armR.localRotation = Quaternion.Euler(swingR, 0, armR);
            _shadow.localPosition = new Vector3(0, held.HasValue ? -0.25f : 0.012f, 0);

            // Stimmungsfrisur
            bool sad = e.Mood < 45;
            _hairMesh.sharedMesh = Models.Hair(sad);
            float droop = Mathf.InverseLerp(70f, 20f, e.Mood);
            _hair.localRotation = Quaternion.Euler(-droop * 55f, 0, Mathf.Sin(_phase * 0.7f) * (e.Mood > 70 ? 9f : 2f));
            _hair.localScale = new Vector3(1f + droop * 0.15f, 1f - droop * 0.55f, 1f);

            bool casting = !held.HasValue && e.Activity == null && e.Working && e.Job is FishJob;
            Cast(casting ? (FishJob)e.Job : null, size * 1.15f);

            bool tool = !casting && !asleep && !held.HasValue && e.CarriedCount == 0 &&
                        (e.Job.Kind == JobKind.Lumber || e.Job.Kind == JobKind.Mine || e.Job.Kind == JobKind.Fish ||
                         e.Job.Kind == JobKind.Build || e.Job.Kind == JobKind.Fight ||
                         e.Job.Kind == JobKind.Workshop && e.Job.Building.Type.Kind == BuildingKind.Field);
            _tool.gameObject.SetActive(tool);
            if (tool) _toolMesh.sharedMesh = Models.Tool(e.Job.Kind);

            _cargo.gameObject.SetActive(e.CarriedCount > 0);
            if (e.CarriedCount > 0)
            {
                _cargoMesh.sharedMesh = Models.Cargo(e.Carried);
                armL = -160; armR = 160;
                _armL.localRotation = Quaternion.Euler(0, 0, armL);
                _armR.localRotation = Quaternion.Euler(0, 0, armR);
            }
            _cart.gameObject.SetActive(e.Job is CaravanJob caravan && caravan.HasCart && !held.HasValue);

            UpdatePin();
            var emote = Trouble.HasValue && !asleep ? Trouble : Emote(e);
            if (emote != _emote)
            {
                _emote = emote;
                _bubble.gameObject.SetActive(emote.HasValue);
                if (emote.HasValue) _bubbleRenderer.sharedMaterial = Sprites.IconMaterial(emote.Value, false);
            }
            // Wer untätig ist oder wo es hakt, verrät man dem Gegner nicht.
            if (SecretLayer != 0 && emote.HasValue)
            {
                int layer = emote == IconKind.Alarm || Trouble.HasValue ? SecretLayer : 0;
                foreach (var t in _bubble.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            }
            if (emote.HasValue)
                _bubble.localPosition = new Vector3(0, (asleep ? 0.55f : 0.98f) + Mathf.Sin(_phase * 0.8f) * 0.03f, 0);
        }

        private void Cast(FishJob job, float scale)
        {
            if (job == null)
            {
                if (_angle != null) _angle.gameObject.SetActive(false);
                return;
            }
            if (_angle == null)
            {
                _angle = new GameObject("angel").transform;
                _angle.SetParent(Root.transform, false);
                MeshBuilder.Spawn("rute", Models.Rod, _angle);
                _line = MeshBuilder.Spawn("schnur", Models.FishingLine, _angle).transform;
                _bobber = MeshBuilder.Spawn("schwimmer", Models.Bobber, _angle).transform;
            }
            _angle.gameObject.SetActive(true);
            // Der Schwimmer liegt draußen auf dem Wasser und dümpelt.
            float out_ = Mathf.Clamp((job.Water - Errling.Position).Length / scale, 0.75f, 1.6f);
            var bob = new Vector3(0.03f, 0.01f + Mathf.Sin(_phase * 0.35f) * 0.012f, out_);
            _bobber.localPosition = bob;
            var way = bob + Vector3.up * 0.06f - Models.RodTip;
            _line.localPosition = Models.RodTip;
            _line.localRotation = Quaternion.FromToRotation(Vector3.up, way);
            _line.localScale = new Vector3(1, way.magnitude, 1);
        }

        private IconKind? Emote(Errling e)
        {
            if (e.IsAsleep) return IconKind.Sleep;
            switch (e.Activity)
            {
                case GossipActivity _: return IconKind.Talk;
                case DaydreamActivity _: return IconKind.Dream;
                case WatchAnimalActivity _: return IconKind.Animal;
                case PanicActivity _: return IconKind.Alarm;
            }
            if (e.Activity == null && e.Job.Kind == JobKind.Idle && Own && !e.IsChild) return IconKind.Alarm;
            if (e.Mood < 30) return IconKind.Angry;
            return null;
        }
    }
}
