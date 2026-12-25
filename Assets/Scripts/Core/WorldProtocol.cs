namespace PhamNhanVanDao.Core
{
    #pragma warning disable CS0649 // Deserialized from the other side of the connection.
    // Cùng cấu trúc dữ liệu cho JsonUtility của Unity và System.Text.Json trên server.
    [System.Serializable]
    internal struct HandPose
    {
        public float x, y, z, angle, width, height;
        public int order;
    }

    [System.Serializable]
    internal struct WeaponPose
    {
        public int sword, weapon, relic, move, swing;
        public bool riding, armed, attacking, hands;
        public HandPose main, off;
        public float aimX, aimY, gripX, gripY, phase, landing, speed;
    }

    // Tư thế thi triển chỉ dùng để vẽ. Server xử lý sát thương riêng qua PostAction.
    [System.Serializable]
    internal sealed class SkillPose
    {
        public string id = "", field = "", mark = "", guard = "";
        public int serial, beat, firstSword, rushLeg;
        public float age, duration, release, arrival, startX, startY, goalX, goalY;
        public float fieldX, fieldY, radius, markX, markY, guardianAge, guardianLeft;
        public float fromX, fromY, targetX, targetY;
        public bool ultimate, rushHit;
        public float[] swordTargets = System.Array.Empty<float>();
    }

    [System.Serializable]
    internal struct DuelState
    {
        public const int MaxHp = 100;
        public int arena, hp, down, damage;
        public bool protectedSpawn;
    }

    [System.Serializable]
    internal struct PostAction
    {
        public const int Strike = 1, Place = 2, Remove = 3, Skill = 4;
        public bool sturdy;
        public int damage;
        public string target;
        public int cast, beat;
        public float aimX, aimY;
        public bool bonus, marked, empowered;
        public string caption, source;
        public int kind, index, generation, move;
        public float x, y;
    }

    [System.Serializable]
    internal struct PostState
    {
        public const int MaxHp = 300, SturdyHp = 5000;
        public int capacity, serial;
        public string caption, source;
        internal static readonly (float x, float y)[] TrainingSites =
        {
            new(-31.5f, -29.5f), new(-28.5f, -29.5f), new(-15.5f, -29.5f), new(-12.5f, -29.5f),
            new(-31.5f, -20.5f), new(-12.5f, -20.5f),
            new(-23f, -2f), new(-10f, -2f), new(-23f, 6.5f), new(-10f, 6.5f)
        };
        public bool placed;
        public float x, y, knockX, knockY, age;
        public int generation, hp, damage, move;
    }
    #pragma warning restore CS0649
}
