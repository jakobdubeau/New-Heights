using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NewHeights
{
    public class LevelTask : MonoBehaviour
    {
        public int levelIndex;
        public Transform panelAnchor;
        public Material breathMaterial;

        public static LevelTask Current { get; private set; }
        public bool IsComplete { get; private set; }

        TaskGoal[] _goals;
        TMP_Text _checklist, _status, _breathText;
        Button _returnButton;
        Transform _orb;
        float _refresh;

        const float BreatheIn = 4f, BreatheOut = 6f;

        void Awake() => Current = this;

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        void Start()
        {
            _goals = FindObjectsByType<TaskGoal>(FindObjectsInactive.Exclude).OrderBy(g => g.order).ToArray();
            foreach (var g in _goals) g.Completed += OnGoalCompleted;
            BuildPanel();
            BuildBreathingGuide();
            RefreshChecklist();
        }

        void BuildPanel()
        {
            var def = GameSession.Levels[levelIndex];
            var a = panelAnchor ? panelAnchor : transform;
            var panel = UIFactory.Panel("Level Panel", null, a.position, a.rotation, new Vector2(900, 760));

            UIFactory.Label(panel, def.Title, 58, FontStyles.Bold);
            float h = def.HeightFor(GameSession.Exposure);
            UIFactory.Label(panel, $"Height: {h:0} m  ({GameSession.Exposure} exposure, railings {(GameSession.Railings ? "on" : "off")})", 30)
                .color = new Color(0.75f, 0.85f, 1f);
            _checklist = UIFactory.Label(panel, "", 36, FontStyles.Normal, TextAlignmentOptions.Left);
            _status = UIFactory.Label(panel, "Leave at any time with the Menu button (Esc on keyboard).", 28);
            _status.color = new Color(0.8f, 0.8f, 0.8f);

            var row = UIFactory.Row(panel, 96);
            _returnButton = UIFactory.Button(row, "Leave level", ReturnToHub, 38, UIFactory.DangerColor);
        }

        void BuildBreathingGuide()
        {
            var a = panelAnchor ? panelAnchor : transform;
            var pos = a.position + a.right * 0.66f + Vector3.up * 0.12f;
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Breathing Orb";
            Destroy(orb.GetComponent<Collider>());
            orb.transform.position = pos;
            if (breathMaterial) orb.GetComponent<MeshRenderer>().sharedMaterial = breathMaterial;
            orb.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _orb = orb.transform;

            var label = UIFactory.Panel("Breathing Label", null, pos + Vector3.down * 0.2f, a.rotation, new Vector2(320, 80));
            label.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            label.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            _breathText = UIFactory.Label(label, "Breathe in", 34, FontStyles.Italic);
            _breathText.color = new Color(0.75f, 0.9f, 1f);
        }

        void Update()
        {
            if (_orb)
            {
                float t = Time.time % (BreatheIn + BreatheOut);
                bool inhale = t < BreatheIn;
                float k = inhale ? Mathf.SmoothStep(0, 1, t / BreatheIn) : Mathf.SmoothStep(1, 0, (t - BreatheIn) / BreatheOut);
                _orb.localScale = Vector3.one * Mathf.Lerp(0.07f, 0.17f, k);
                _breathText.text = inhale ? "Breathe in..." : "...and out";
            }

            _refresh -= Time.deltaTime;
            if (_refresh <= 0)
            {
                _refresh = 0.2f;
                RefreshChecklist();
            }
        }

        void RefreshChecklist()
        {
            if (!_checklist) return;
            var sb = new StringBuilder();
            foreach (var group in _goals.GroupBy(g => g.label))
            {
                var goals = group.ToArray();
                int done = goals.Count(g => g.IsDone);
                bool all = done == goals.Length;
                string detail = "";
                if (!all && goals[0].kind == GoalKind.Gaze)
                    detail = $"  ({goals[0].GazeTime:0.0} / {goals[0].gazeSeconds:0} s)";
                else if (goals.Length > 1)
                    detail = $"  ({done}/{goals.Length})";
                sb.AppendLine(all
                    ? $"<color=#7FE39A>- <s>{group.Key}</s>  done</color>"
                    : $"- {group.Key}{detail}");
            }
            _checklist.text = sb.ToString().TrimEnd();
        }

        void OnGoalCompleted(TaskGoal g)
        {
            RefreshChecklist();
            if (IsComplete || _goals.Any(x => !x.IsDone)) return;

            IsComplete = true;
            GameSession.Completed[levelIndex] = true;
            ProceduralAudio.PlayAt(ProceduralAudio.Chime, Camera.main ? Camera.main.transform.position : transform.position, 0.6f);
            _status.text = "Task complete. Stay as long as you like, then return to the hub.";
            _status.color = new Color(0.6f, 1f, 0.7f);
            UIFactory.SetButtonText(_returnButton, "Return to hub");
            UIFactory.SetButtonColor(_returnButton, UIFactory.SelectedColor);
        }

        public void ReturnToHub() => SceneFlow.ReturnToHub(levelIndex, IsComplete);
    }
}
