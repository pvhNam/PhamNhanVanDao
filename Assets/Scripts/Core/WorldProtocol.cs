namespace PhamNhanVanDao.Core
{
    #pragma warning disable CS0649 // Deserialized from the other side of the connection.
    // Cùng cấu trúc dữ liệu cho JsonUtility của Unity và System.Text.Json trên server.
    [System.Serializable]
    internal struct WeaponPose
    {
        public int sword, weapon, relic, move, swing;
        public bool riding, armed, attacking;
        public float aimX, aimY, gripX, gripY, phase, landing, speed;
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
        public const int Strike = 1, Place = 2, Remove = 3;
        public int kind, index, generation, move;
        public float x, y;
    }

    [System.Serializable]
    internal struct PostState
    {
        public const int MaxHp = 300;
        public bool placed;
        public float x, y, knockX, knockY, age;
        public int generation, hp, damage, move;
    }
    #pragma warning restore CS0649
}
