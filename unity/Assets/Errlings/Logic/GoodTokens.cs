using Errlings.Sim;

namespace Errlings.Logic
{
    /// <summary>Platzhalter wie <c>{Log}</c>, die die Textdarstellung durch Symbole ersetzt.</summary>
    public static class GoodTokens
    {
        public static string Of(Good g) => "{" + (g == Good.SmokedFish ? "Smoked" : g.ToString()) + "}";

        /// <summary>Ersetzt ausgeschriebene Warennamen am Ende (Meldungen der Simulation) durch Symbole.</summary>
        public static string Replace(string text)
        {
            foreach (var g in Goods.All)
                if (text.EndsWith(": " + Goods.Name(g))) return text.Substring(0, text.Length - Goods.Name(g).Length) + Of(g);
            return text;
        }
    }
}
