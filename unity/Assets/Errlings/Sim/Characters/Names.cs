namespace Errlings.Sim
{
    public static class Names
    {
        private static readonly string[] First =
        {
            "Bibi", "Muck", "Pelle", "Lumi", "Knolle", "Fips", "Wanda", "Pim", "Rübe", "Tilli", "Momo", "Nuss", "Flocke", "Ole",
            "Pippa", "Krümel", "Jette", "Bommel", "Ida", "Zausel", "Mimi", "Kuno", "Trudi", "Schnuffi", "Pauli", "Lotte", "Hubs",
            "Frieda", "Wutz", "Enzo", "Nele", "Quirin", "Sumsi", "Oskar", "Minze", "Theo", "Greta", "Fussel", "Juri", "Kiki"
        };

        public static string Next(Rng rng, int id) => First[(id * 7 + rng.Range(0, First.Length)) % First.Length];
    }
}
