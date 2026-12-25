using System.Text;
using System.Text.RegularExpressions;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Kurzer Text auf einem Kärtchen, dem Kopf eines Spielers zugewandt.</summary>
    public sealed class Note
    {
        private const int Columns = 40;
        private readonly Transform _root, _card;
        private readonly Transform _content;
        private string _shown = "";

        public Note(Transform parent, string name, float alpha = 1f)
        {
            _root = new GameObject(name).transform;
            _root.SetParent(parent, false);
            _card = Sprites.Card(_root, 1, 1, 0.4f, true, 115, alpha).transform;
            _content = new GameObject("inhalt").transform;
            _content.SetParent(_root, false);
            _card.gameObject.SetActive(false);
        }

        public bool Visible { set => _root.gameObject.SetActive(value); }
        public GameObject Root => _root.gameObject;

        public void Write(string text)
        {
            text = Wrap(text, Columns);
            if (_shown == text) return;
            _shown = text;
            // Die Ebene des Spielers weiterreichen, sonst sähe der andere die Symbole.
            _content.gameObject.layer = _root.gameObject.layer;
            var size = IconText.Build(_content, text, 1f, Style.Ink, true, 120);
            _card.gameObject.SetActive(text.Length > 0);
            if (text.Length > 0) Sprites.Resize(_card, size.x + 1f, size.y + 0.3f, 0.4f);
        }

        /// <param name="height">Zeilenhöhe in Welteinheiten.</param>
        public void Place(Vector3 position, float height, Quaternion rotation)
        {
            _root.position = position;
            _root.localScale = Vector3.one * height;
            _root.rotation = rotation;
        }

        public static string Wrap(string text, int columns)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var result = new StringBuilder();
            foreach (var line in text.Split('\n'))
            {
                if (result.Length > 0) result.Append('\n');
                // Passt die Zeile, bleiben ihre Abstände erhalten; Symbole zählen nur wie ein Zeichen.
                if (Regex.Replace(Regex.Replace(line, "<[^>]*>", ""), @"\{\w+\}", "#").Length <= columns) { result.Append(line); continue; }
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
