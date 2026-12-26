namespace Errlings.Sim
{
    /// <summary>Zentrale Stellschrauben (Erklärung in docs/spielregeln.md).</summary>
    public static class Balance
    {
        public const float SecondsPerGameHour = 25f;
        public const float WorkHoursUntilTired = 8f;
        public const float SleepHours = 3.5f;
        /// <summary>So viele Arbeitsstunden genügen, um bei Nacht schlafen zu gehen.</summary>
        public const float TiredEnoughForNight = 4f;
        /// <summary>So lange hält Wecken vor: eine gute halbe Minute Zeit, ihn einzuteilen.</summary>
        public const float WokenSeconds = 40f;
        public const float BoredAfterHours = 4f;
        public const float BoredomMoodPerHour = 4f;
        public const float WalkSpeed = 1.7f;
        public const float CarrySpeed = 1.4f;
        public const int CarryLoad = 3;
        public const float HungryMoodPenalty = 18f;
        public const float ThreatSeconds = 120f;
        /// <summary>Die dritte Drohung innerhalb dieser Zeit schlägt ihn in die Flucht.</summary>
        public const float FrightWindow = 300f;
        public const int FrightsToFlee = 3;
        /// <summary>So lange läuft er davon und lässt sich nichts mehr androhen.</summary>
        public const float FleeSeconds = 60f;
        /// <summary>Umkreis der Gruppendrohung.</summary>
        public const float GroupThreatRadius = 2.5f;
        public const float RumorSeconds = 45f;
        /// <summary>Mittlere Sekunden zwischen spontanen Ablenkungen eines Errlings.</summary>
        public const float DistractionEverySeconds = 260f;
        public const float StuckCloudSeconds = 60f;
        public const float StuckMoodSeconds = 120f;
        public const float StuckQuitSeconds = 180f;
        public const float BuildHealthStart = 0.3f;
        public const float ChildSeconds = 120f;
        public const int MaxErrlingsPerFaction = 40;
        public const int CaravanGoods = 8;
        public const float CaravanSeconds = 45f;
        public const float AttackRange = 6f;
        /// <summary>So weit darf ein neuer Bauplan höchstens vom nächsten fertigen eigenen Haus entfernt sein.</summary>
        public const float BuildReach = 10f;
        /// <summary>So weit darf eine neue Raufmarke höchstens vom nächsten fertigen eigenen Haus entfernt sein.</summary>
        public const float FlagReach = 12f;

        // ---- Kriegswirtschaft ----
        /// <summary>So lange reicht ein Proviantbrot im Einsatz.</summary>
        public const float RationSeconds = 180f;
        /// <summary>Ohne Proviant rauft man nur mit dieser Kraft.</summary>
        public const float HungryFighting = 0.5f;
        /// <summary>Ein Gold Sold reicht so lange (ein Spieltag).</summary>
        public const float PaySeconds = DayCycle.Hours * SecondsPerGameHour;
        public const int ThrowsPerStone = 2;
        /// <summary>Anteil der Baukosten, den eine Reparatur von Grund auf kostet.</summary>
        public const float RepairShare = 0.5f;
        /// <summary>Unter diesem Anteil der Lebenspunkte gilt ein Haus als beschädigt.</summary>
        public const float DamagedBelow = 0.9f;
        public const int FoodPerChild = 3;
        /// <summary>So lange ohne neues Material, dann wird eine stillstehende Baustelle gemeldet.</summary>
        public const float SiteStallSeconds = 60f;
        /// <summary>So gut muss die Laune im Schnitt sein, damit Nachwuchs kommt.</summary>
        public const int ChildMood = 50;
        /// <summary>Auf braunem Hügelboden dauert eine Ernte so viel länger: halber Ertrag.</summary>
        public const float PoorSoilSlowdown = 2f;

        // ---- Hasen-Kängurus ----
        /// <summary>Der Anfang bleibt ruhig: Der erste kommt nach dieser Zeit.</summary>
        public const float HareFirstSeconds = 240f;
        public const float HareEveryMin = 25f, HareEveryMax = 50f;
        public const float HareSpeed = 0.55f, HareFleeSpeed = 2.6f;
        public const float HareSmellRange = 4f;
        /// <summary>Anteil der Wege, die in Richtung eines Feldes führen.</summary>
        public const float HareCurious = 0.55f;
        /// <summary>So viele Schritte geht er einem gefundenen Weg nach, bevor er neu überlegt.</summary>
        public const int HareLeg = 8;
        public const float HareStayMin = 60f, HareStayMax = 130f;
        /// <summary>So lange lässt ein satter oder verjagter Hase Felder links liegen.</summary>
        public const float HareFullSeconds = 60f;
        /// <summary>So oft frisst jeder Hase ein fertiges Korn vom Feld.</summary>
        public const float HareNibbleSeconds = 25f;
        /// <summary>Ab so vielen bringt ein Feld nichts mehr ein.</summary>
        public const int HaresToRuin = 3;
        public const float ChaseMoodPerSecond = 0.35f;
        public const float GuardSightRange = 4f;
        public const float GuardBoredSeconds = 90f, GuardBoredomPerSecond = 0.12f;
        public const int FencePlanks = 6;
        /// <summary>Womit eine Partie beginnt: ein Feld und ein Häppchen. Alles Weitere wird erarbeitet.</summary>
        public const int StartLogs = 4, StartStone = 2, StartBread = 8;
    }
}
