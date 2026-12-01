using UnityEngine.SceneManagement;

namespace NewHeights
{
    public static class SceneFlow
    {
        static bool _loading;

        public static void LoadLevel(int index)
        {
            GameSession.Attempts[index]++;
            Load(GameSession.Levels[index].Scene);
        }

        public static void ReturnToHub(int fromLevel, bool completed)
        {
            GameSession.PendingRatingLevel = fromLevel;
            GameSession.PendingRatingCompleted = completed;
            Load(GameSession.HubScene);
        }

        public static void Load(string scene)
        {
            if (_loading) return;
            _loading = true;
            void Go()
            {
                _loading = false;
                SceneManager.LoadScene(scene);
            }
            if (ScreenFader.Instance != null) ScreenFader.Instance.FadeOut(Go);
            else Go();
        }
    }
}
