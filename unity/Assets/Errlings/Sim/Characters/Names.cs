namespace Errlings.Sim
{
    /// <summary>
    /// Die Namen je Sprache, keine Übersetzungen voneinander. Ein Errling behält seine Nummer in der Liste und heißt
    /// nach einem Sprachwechsel entsprechend anders. Alle drei Listen sind gleich lang.
    /// </summary>
    public static class Names
    {
        private static readonly string[][] Lists =
        {
            new[]
            {
                "Bibi", "Muck", "Pelle", "Lumi", "Knolle", "Fips", "Wanda", "Pim", "Rübe", "Tilli", "Momo", "Nuss",
                "Flocke", "Ole", "Pippa", "Krümel", "Jette", "Bommel", "Ida", "Zausel", "Mimi", "Kuno", "Trudi", "Schnuffi",
                "Pauli", "Lotte", "Hubs", "Frieda", "Wutz", "Enzo", "Nele", "Quirin", "Sumsi", "Oskar", "Minze", "Theo",
                "Greta", "Fussel", "Juri", "Kiki", "Fine", "Puck", "Wuschel", "Lenchen", "Hummel", "Keks", "Mats", "Zwetschge",
                "Polly", "Bruno", "Murmel", "Elli", "Spatz", "Anton", "Nupsi", "Romy", "Kauz", "Liesl", "Pfiffi", "Hanni",
                "Moppel", "Karlo", "Flummi", "Ronja", "Stups", "Emil", "Wölkchen", "Toni", "Pünktchen", "Balu", "Mücke", "Resi",
                "Tapsi", "Quaste", "Lotti", "Benno", "Fleck", "Susi", "Zipfel", "Ferdi", "Nougat", "Gundel", "Piet", "Schnecke",
                "Käthe", "Flitz", "Mausi", "Jonte", "Kleks", "Wilma", "Purzel", "Levi", "Brösel", "Mieze", "Fridolin", "Pflaume"
            },
            new[]
            {
                "Bibby", "Muffin", "Pip", "Lumi", "Nugget", "Fizz", "Wanda", "Pim", "Turnip", "Tilly", "Momo", "Hazel",
                "Flake", "Ollie", "Pippa", "Crumble", "Jellybean", "Bobble", "Ivy", "Scruff", "Mimi", "Kip", "Trudy", "Snuffles",
                "Paddy", "Lottie", "Hubble", "Freddie", "Wiggles", "Enzo", "Nell", "Quill", "Buzzy", "Ozzie", "Minty", "Teddy",
                "Greta", "Fuzz", "Juno", "Kiki", "Fern", "Puck", "Mop", "Lulu", "Bumble", "Biscuit", "Milo", "Plum",
                "Polly", "Bruno", "Marble", "Ellie", "Sparrow", "Toby", "Nibbles", "Rosie", "Hoot", "Lizzie", "Whistle", "Honey",
                "Dumpling", "Charlie", "Bounce", "Robin", "Snub", "Alfie", "Cloudy", "Toffee", "Dot", "Bear", "Midge", "Tansy",
                "Paws", "Tassel", "Lolly", "Benny", "Freckle", "Susie", "Sprout", "Ferdie", "Fudge", "Goldie", "Pete", "Snail",
                "Katie", "Zippy", "Mouse", "Jojo", "Smudge", "Willa", "Tumble", "Levi", "Sprinkle", "Kitty", "Fergus", "Damson"
            },
            new[]
            {
                "보리", "콩이", "두부", "루미", "감자", "뽀미", "완두", "핌", "순무", "또리", "모모", "호두",
                "눈송이", "올리", "삐약", "부스러기", "젤리", "방울", "아리", "더벅", "미미", "꾸꾸", "토리", "킁킁",
                "바우", "로로", "쫑이", "다래", "꿀꿀", "은비", "나래", "깨비", "붕붕", "오이", "민트", "곰돌",
                "가람", "솜털", "주리", "키키", "초롱", "장난", "뭉치", "라온", "호박", "과자", "마루", "자두",
                "폴리", "밤톨", "구슬", "하늬", "짹짹", "돌이", "냠냠", "장미", "부엉", "달래", "휘휘", "꿀떡",
                "만두", "찰떡", "통통", "새봄", "콩콩", "아롱", "구름", "사탕", "점박", "복실", "모기", "송이",
                "아장", "술술", "롤리", "벼리", "점순", "수수", "새싹", "포도", "엿가락", "금동", "피피", "달팽",
                "까미", "쌩쌩", "생쥐", "조조", "얼룩", "윌라", "데굴", "레비", "솔솔", "나비", "동동", "앵두"
            }
        };

        public static int Count => Lists[0].Length;

        public static string Get(int name) => Lists[(int)Loc.Current][name];

        /// <summary>Wählt einen Namen, den gerade niemand trägt (solange es freie gibt).</summary>
        public static int Next(Rng rng, int id, System.Predicate<int> taken)
        {
            int start = (id * 7 + rng.Range(0, Count)) % Count;
            for (int i = 0; i < Count; i++)
                if (!taken((start + i) % Count)) return (start + i) % Count;
            return start;
        }
    }
}
