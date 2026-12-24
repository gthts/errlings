using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Weist auf Orte hin: im Ausschnitt mit einem Symbol darüber, sonst mit einem Pfeil am Rand.</summary>
    public sealed class AlertPointers
    {
        private readonly Transform _root;
        private readonly int _layer;

        public AlertPointers(Transform root, int layer) { _root = root; _layer = layer; }

        private readonly (GameObject arrow, GameObject icon)[] _pointers = new (GameObject, GameObject)[Alert.Most];
        /// <summary>Sichtbare Pfeile am Rand (für den Selbsttest).</summary>
        public int Count { get; private set; }

        /// <summary>Weist auf Orte hin: im Ausschnitt mit einem Symbol darüber, sonst mit einem Pfeil am Rand.</summary>
        public void Update(IReadOnlyList<Alert> alerts, bool visible, WorldView scene, PlayerView view, Quaternion gaze)
        {
            Count = 0;
            for (int i = 0; i < _pointers.Length; i++)
            {
                var (arrow, icon) = _pointers[i];
                if (i >= alerts.Count || !visible)
                {
                    if (arrow != null) { arrow.SetActive(false); icon.SetActive(false); }
                    continue;
                }
                var alert = alerts[i];
                if (arrow == null)
                {
                    arrow = Sprites.Icon(IconKind.Pointer, _root, 1f, onTop: true, order: 20);
                    icon = Sprites.Icon(alert.Icon, _root, 1f, onTop: true, order: 21);
                    FloatingPanel.SetLayer(arrow, _layer);
                    FloatingPanel.SetLayer(icon, _layer);
                    _pointers[i] = (arrow, icon);
                }
                arrow.SetActive(true);
                icon.SetActive(true);
                icon.GetComponent<MeshRenderer>().sharedMaterial = Sprites.IconMaterial(alert.Icon, true, 21);
                var at = scene.Terrain.World(alert.At);
                var way = at - view.Center;
                way.y = 0;
                float size = view.Span * 0.06f;
                bool outside = way.magnitude > view.Span * 0.42f;
                var spot = at + Vector3.up * (size * 1.6f);
                arrow.SetActive(outside);
                if (outside)
                {
                    Count++;
                    var dir = way.normalized;
                    var edge = view.Center + dir * (view.Span * 0.34f) + Vector3.up * (size * 1.2f);
                    float pulse = 1f + Mathf.Sin(Time.time * 7f) * 0.12f;
                    arrow.transform.position = edge + dir * size;
                    arrow.transform.rotation = Quaternion.Euler(90, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0);
                    arrow.transform.localScale = Vector3.one * (size * pulse);
                    spot = edge - dir * (size * 0.3f);
                }
                icon.transform.position = spot;
                icon.transform.rotation = gaze;
                icon.transform.localScale = Vector3.one * size;
            }
        }
    }
}
