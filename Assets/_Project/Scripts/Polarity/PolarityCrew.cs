using UnityEngine;

namespace MazeParty.Polarity
{
    internal enum CrewMember : byte { Rabbit, Bear, Tiger }

    internal static class PolarityCrew
    {
        private static readonly string[] Prefabs =
        {
            "RedScarfRabbit/RedScarfRabbit", "TrailBear/TrailBear", "AmberTiger/AmberTiger"
        };
        public static readonly string[] Names = { "토끼", "곰", "호랑이" };
        public static readonly string[] Outfits = { "빨간 스카프", "숲길 탐험복", "남색 재킷" };
        public static bool IsValid(int id) => id >= 0 && id < Prefabs.Length;
        public static GameObject Prefab(CrewMember member) => Resources.Load<GameObject>(Prefabs[(int)member]);
    }
}
