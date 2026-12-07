using System;

namespace DungeonSkills.Items
{
    /// <summary>
    /// Every piece of gear has a 1-5 star quality. Crafted gear earns its stars in the forge's
    /// rhythm minigame; dropped gear rolls them randomly, usually low. Stars scale the item's
    /// base stats (prefix bonuses are separate).
    /// </summary>
    public static class StarRating
    {
        public const int Max = 5;
        static readonly float[] Mults = { 1f, 0.75f, 0.88f, 1f, 1.15f, 1.3f };
        static readonly int[] DropWeights = { 40, 30, 18, 9, 3 };

        public const string Gold = "ffcf4a";
        public const string Empty = "5a5566";

        public static float Multiplier(int stars) => Mults[Math.Max(0, Math.Min(Max, stars))];

        /// <summary>Random stars for dropped gear: 1★ 40%, 2★ 30%, 3★ 18%, 4★ 9%, 5★ 3%.</summary>
        public static int RollDrop(Random rng)
        {
            int total = 0;
            foreach (var w in DropWeights) total += w;
            int r = rng.Next(total);
            for (int i = 0; i < DropWeights.Length; i++)
            {
                if (r < DropWeights[i]) return i + 1;
                r -= DropWeights[i];
            }
            return 1;
        }

        public static float DropChance(int stars)
        {
            int total = 0;
            foreach (var w in DropWeights) total += w;
            return stars < 1 || stars > Max ? 0f : DropWeights[stars - 1] / (float)total;
        }

        /// <summary>Rhythm accuracy (0..1) to stars.</summary>
        public static int FromAccuracy(float accuracy)
        {
            if (accuracy >= 0.95f) return 5;
            if (accuracy >= 0.82f) return 4;
            if (accuracy >= 0.65f) return 3;
            if (accuracy >= 0.45f) return 2;
            return 1;
        }

        public static readonly float[] AccuracyThresholds = { 0f, 0.45f, 0.65f, 0.82f, 0.95f };

        /// <summary>"★★★☆☆" with rich-text colours.</summary>
        public static string Text(int stars)
        {
            if (stars <= 0) return "";
            stars = Math.Min(Max, stars);
            return $"<color=#{Gold}>{new string('★', stars)}</color><color=#{Empty}>{new string('★', Max - stars)}</color>";
        }

        public static string Label(int stars)
        {
            switch (stars)
            {
                case 1: return "Crude";
                case 2: return "Rough";
                case 3: return "Fine";
                case 4: return "Superb";
                case 5: return "Masterwork";
                default: return "";
            }
        }
    }
}
