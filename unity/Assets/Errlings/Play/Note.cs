using System.Text;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Kurzer Text auf einem Kärtchen, dem Kopf eines Spielers zugewandt.</summary>
    public sealed class Note
    {
        private const int Columns = 40;
        private readonly Transform _root, _card;
        private readonly TextMesh _text;

        public Note(Transform parent, string name)
        {
            _root = new GameObject(name).transform;
            _root.SetParent(parent, false);
            _card = Sprites.Icon(IconKind.Card, _root, 1f, true, 115).transform;
            _text = Sprites.Label("", _root, 1f, Style.Ink, true);
            _card.gameObject.SetActive(false);
        }

        public bool Visible { set => _root.gameObject.SetActive(value); }

        public void Write(string text)
        {
            text = Wrap(text, Columns);
            if (_text.text == text) return;
            _text.text = text;
            var size = _text.GetComponent<MeshRenderer>().localBounds.size;
            _card.gameObject.SetActive(text.Length > 0);
            _card.localScale = new Vector3(size.x + 1.8f, size.y + 0.5f, 1);
        }

        /// <param name="height">Zeilenhöhe in Welteinheiten.</param>
        public void Place(Vector3 position, float height, Vector3 eye)
        {
            _root.position = position;
            _root.localScale = Vector3.one * height;
            _root.rotation = Quaternion.LookRotation(position - eye, Vector3.up);
        }

        public static string Wrap(string text, int columns)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var result = new StringBuilder();
            foreach (var line in text.Split('\n'))
            {
                if (result.Length > 0) result.Append('\n');
                int used = 0;
                foreach (var word in line.Split(' '))
                {
                    if (word.Length == 0) continue;
                    if (used > 0 && used + 1 + word.Length > columns) { result.Append('\n'); used = 0; }
                    else if (used > 0) { result.Append(' '); used++; }
                    result.Append(word);
                    used += word.Length;
                }
            }
            return result.ToString();
        }
    }
}
