using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NewHeights
{
    public class LevelTask : MonoBehaviour
    {
        public int levelIndex;
        public Transform panelAnchor;

        public static LevelTask Current { get; private set; }
        public bool IsComplete { get; private set; }

        TaskGoal[] _goals;
        int _done;
        TMP_Text _progress, _status;
        Button _returnButton;

        void Awake() => Current = this;

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        void Start()
        {
            _goals = FindObjectsByType<TaskGoal>(FindObjectsInactive.Exclude);
            foreach (var g in _goals) g.Completed += OnGoalCompleted;
            BuildPanel();
            UpdateProgress();
        }

        void BuildPanel()
        {
            var def = GameSession.Levels[levelIndex];
            var a = panelAnchor ? panelAnchor : transform;
            var panel = UIFactory.Panel("Level Panel", null, a.position, a.rotation, new Vector2(900, 660));

            UIFactory.Label(panel, def.Title, 58, FontStyles.Bold);
            float h = def.HeightFor(GameSession.Exposure);
            UIFactory.Label(panel, $"Height: {h:0} m  ({GameSession.Exposure} exposure, railings {(GameSession.Railings ? "on" : "off")})", 30)
                .color = new Color(0.75f, 0.85f, 1f);
            UIFactory.Label(panel, def.Task, 36);
            _progress = UIFactory.Label(panel, "", 40, FontStyles.Bold);
            _status = UIFactory.Label(panel, "Breathe slowly and take your time. You can leave whenever you want (Menu button).", 28);
            _status.color = new Color(0.8f, 0.8f, 0.8f);

            var row = UIFactory.Row(panel, 96);
            _returnButton = UIFactory.Button(row, "Leave level", ReturnToHub, 38, UIFactory.DangerColor);
        }

        void OnGoalCompleted(TaskGoal g)
        {
            _done++;
            UpdateProgress();
            if (IsComplete || _done < _goals.Length) return;

            IsComplete = true;
            GameSession.Completed[levelIndex] = true;
            _status.text = "Well done! Stay and look around as long as you like. The longer you stay calm up here, the better.";
            _status.color = new Color(0.6f, 1f, 0.7f);
            UIFactory.SetButtonText(_returnButton, "Return to hub");
            UIFactory.SetButtonColor(_returnButton, UIFactory.SelectedColor);
        }

        void UpdateProgress()
        {
            if (_progress) _progress.text = _done >= _goals.Length ? "Task complete!" : $"Progress: {_done} / {_goals.Length}";
        }

        public void ReturnToHub() => SceneFlow.ReturnToHub(levelIndex, IsComplete);
    }
}
