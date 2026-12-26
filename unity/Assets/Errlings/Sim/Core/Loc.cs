namespace Errlings.Sim
{
    public enum Language { Deutsch, English, Korean }

    /// <summary>
    /// Übersetzt die deutschen Texte im Quelltext. Umgestellt wird nur im Hauptmenü; fehlt ein Eintrag,
    /// bleibt es beim Deutschen.
    /// </summary>
    public static partial class Loc
    {
        public static Language Current = Language.Deutsch;

        /// <summary>So nennt sich die Sprache selbst.</summary>
        public static string Name => Current == Language.Deutsch ? "Deutsch" : Current == Language.English ? "English" : "한국어";

        public static bool Has(string german) => Texts.ContainsKey(german);

        public static string T(string german) =>
            Current != Language.Deutsch && Texts.TryGetValue(german, out var other) ? other[(int)Current - 1] : german;

        /// <summary>Wie <see cref="T"/>, dann {0}, {1} ... ersetzen. Symbolnamen wie {Log} bleiben stehen.</summary>
        public static string F(string german, params object[] args)
        {
            var text = T(german);
            for (int i = 0; i < args.Length; i++) text = text.Replace("{" + i + "}", args[i]?.ToString() ?? "");
            return text;
        }
    }
}
