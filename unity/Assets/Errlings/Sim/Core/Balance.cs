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
        public const float ThreatSeconds = 60f;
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
    }
}
