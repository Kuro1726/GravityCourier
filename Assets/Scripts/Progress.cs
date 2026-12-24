using UnityEngine;

namespace GravityCourier
{
    /// Số sao tốt nhất của mỗi màn, lưu bằng PlayerPrefs. -1 là chưa giao được lần nào.
    public static class Progress
    {
        static string Key(int level) => "stars" + level;

        public static int Stars(int level) => PlayerPrefs.GetInt(Key(level), -1);

        public static bool Unlocked(int level) => level == 0 || Stars(level - 1) >= 0;

        public static void Save(int level, int stars)
        {
            if (stars <= Stars(level)) return;
            PlayerPrefs.SetInt(Key(level), stars);
            PlayerPrefs.Save();
        }
    }
}
