using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>
    /// Modusanzeige und Tagesuhr sitzen, vom Spieler aus gesehen, fest über der rechten und der linken
    /// hinteren Brettecke. Sie schweben hoch in der Luft, denn die Landschaft wirkt wie ein Diorama unter
    /// dem Brett. Damit sie dort trotzdem auf dem Brett zu sehen sind, liegen sie auf der Sichtlinie vom
    /// Auge zur Ecke.
    /// </summary>
    public sealed class CornerDisplay
    {
        private readonly GameObject _mode, _dial, _star, _day;
        private readonly TextMesh _dayText;
        private int _shownDay;
        private Language _shownLanguage;

        public CornerDisplay(Transform root, int layer)
        {
            _mode = Sprites.Icon(IconKind.StickPan, root, 1f, true, 105);
            FloatingPanel.SetLayer(_mode, layer);
            _dial = Sprites.Icon(IconKind.DialDay, root, 1f, true, 104);
            _star = Sprites.Icon(IconKind.Sun, _dial.transform, 0.52f, true, 106);
            // Unter der Uhr: der wievielte Tag läuft.
            _day = new GameObject("tag");
            _day.transform.SetParent(_dial.transform, false);
            _day.transform.localPosition = new Vector3(0, -0.72f, 0);
            Sprites.Card(_day.transform, 1.25f, 0.42f, 0.16f, true, 104);
            _dayText = Sprites.Label("", _day.transform, 0.28f, Style.Ink, true);
            FloatingPanel.SetLayer(_dial, layer);
        }

        public void Update(bool show, bool turning, Simulation sim, PlayerView shown, Vector3 eye, Vector3 near, Quaternion gaze)
        {
            _mode.SetActive(show);
            _dial.SetActive(show && sim != null);
            Place(_mode.transform, 1, shown, eye, near, gaze);
            _mode.GetComponent<MeshRenderer>().sharedMaterial =
                Sprites.IconMaterial(turning ? IconKind.StickTurn : IconKind.StickPan, true, 105);
            if (sim == null) return;

            // Sonne bzw. Mond ziehen im Bogen von links nach rechts über das Zifferblatt.
            Place(_dial.transform, -1, shown, eye, near, gaze);
            // Im Tutorial steht die Zeit still; dort wäre „Tag 1“ nur Ballast.
            _day.SetActive(!sim.Settings.Calm);
            if (_shownDay != sim.Day || _shownLanguage != Loc.Current)
            {
                _shownLanguage = Loc.Current;
                _dayText.text = Loc.T("Tag ") + (_shownDay = sim.Day);
            }
            float hour = sim.Hour;
            bool night = DayCycle.IsNight(hour) || hour >= DayCycle.Dawn;
            float gone = night ? (hour - DayCycle.Nightfall) / (DayCycle.Hours - DayCycle.Nightfall) : hour / DayCycle.Nightfall;
            float angle = Mathf.PI * (1f - Mathf.Clamp01(gone));
            _star.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.27f, Mathf.Sin(angle) * 0.34f - 0.1f, 0);
            _dial.GetComponent<MeshRenderer>().sharedMaterial =
                Sprites.IconMaterial(night ? IconKind.DialNight : IconKind.DialDay, true, 104);
            _star.GetComponent<MeshRenderer>().sharedMaterial =
                Sprites.IconMaterial(night ? IconKind.Moon : IconKind.Sun, true, 106);
        }

        private static void Place(Transform t, int side, PlayerView shown, Vector3 eye, Vector3 near, Quaternion gaze)
        {
            var far = -near;
            var right = Vector3.Cross(Vector3.up, far);
            var corner = shown.Center + right * (shown.Span * 0.56f * side) + far * (shown.Span * 0.4f);
            float above = Mathf.Max(0.01f, eye.y - corner.y);
            float height = Mathf.Min(shown.Span * 0.3f, above * 0.45f);
            float nearer = height / above; // Anteil des Wegs von der Ecke zum Auge
            t.position = Vector3.Lerp(corner, eye, nearer);
            t.rotation = gaze;
            // Näher am Auge entsprechend kleiner, damit sie gleich groß erscheint.
            t.localScale = Vector3.one * (shown.Span * 0.085f * (1f - nearer));
        }
    }
}
