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
        public Vector3 hudOffset = new Vector3(-0.2f, 0.15f, 0.6f);
        public float hudScale = 0.00042f;

        public static LevelTask Current { get; private set; }
        public bool IsComplete { get; private set; }

        TaskGoal[] _goals;
        TMP_Text _checklist, _footer;
        float _refresh;

        void Awake() => Current = this;

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        void Start()
        {
            _goals = FindObjectsByType<TaskGoal>(FindObjectsInactive.Exclude).OrderBy(g => g.order).ToArray();
            foreach (var g in _goals) g.Completed += OnGoalCompleted;
            BuildHud();
            RefreshChecklist();
        }

        void BuildHud()
        {
            var cam = Camera.main;
            var def = GameSession.Levels[levelIndex];
            var hud = UIFactory.Panel("Level HUD", null, Vector3.zero, Quaternion.identity, new Vector2(620, 300), false);
            hud.GetComponent<Image>().color = new Color(0.05f, 0.07f, 0.1f, 0.72f);
            var layout = hud.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 20, 22);
            layout.spacing = 8;

            float h = def.HeightFor(GameSession.Exposure);
            UIFactory.Label(hud, $"{def.Title}  <size=24><color=#9FB8D8>{h:0} m</color></size>", 36, FontStyles.Bold, TextAlignmentOptions.Left);
            _checklist = UIFactory.Label(hud, "", 27, FontStyles.Normal, TextAlignmentOptions.Left);
            _footer = UIFactory.Label(hud, "Menu / Esc: leave level", 22, FontStyles.Italic, TextAlignmentOptions.Left);
            _footer.color = new Color(0.7f, 0.75f, 0.8f);

            if (cam)
            {
                hud.SetParent(cam.transform, false);
                hud.localPosition = hudOffset;
                hud.localRotation = Quaternion.LookRotation(hudOffset.normalized, Vector3.up);
                hud.localScale = Vector3.one * hudScale;
                var overlay = new Material(Shader.Find("UI/Default"));
                overlay.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
                foreach (var g in hud.GetComponentsInChildren<Graphic>())
                {
                    g.raycastTarget = false;
                    if (g is TMP_Text t)
                    {
                        var m = new Material(t.fontSharedMaterial);
                        m.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
                        m.renderQueue = 4001;
                        t.fontMaterial = m;
                    }
                    else
                    {
                        g.material = overlay;
                        overlay.renderQueue = 4000;
                    }
                }
            }
        }

        void Update()
        {
            _refresh -= Time.deltaTime;
            if (_refresh > 0) return;
            _refresh = 0.2f;
            RefreshChecklist();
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
                    detail = $"  <color=#9FB8D8>{goals[0].GazeTime:0.0}/{goals[0].gazeSeconds:0}s</color>";
                else if (!all && goals.Length > 1)
                    detail = $"  <color=#9FB8D8>{done}/{goals.Length}</color>";
                sb.AppendLine(all ? $"<color=#7FE39A>+ <s>{group.Key}</s></color>" : $"- {group.Key}{detail}");
            }
            _checklist.text = sb.ToString().TrimEnd();
        }

        void OnGoalCompleted(TaskGoal g)
        {
            RefreshChecklist();
            if (IsComplete || _goals.Any(x => !x.IsDone)) return;

            IsComplete = true;
            GameSession.Completed[levelIndex] = true;
            var cam = Camera.main;
            ProceduralAudio.PlayAt(ProceduralAudio.Chime, cam ? cam.transform.position : transform.position, 0.6f);
            _footer.text = "<color=#7FE39A>Level complete!</color>  Menu / Esc: return to hub";
            ShowCompletePanel(cam);
        }

        void ShowCompletePanel(Camera cam)
        {
            if (!cam) return;
            var fwd = cam.transform.forward;
            fwd.y = 0;
            fwd = fwd.sqrMagnitude < 0.01f ? Vector3.forward : fwd.normalized;
            var pos = cam.transform.position + fwd * 1.3f + Vector3.down * 0.15f;
            var panel = UIFactory.Panel("Complete Panel", null, pos, Quaternion.LookRotation(fwd), new Vector2(760, 300));
            UIFactory.Label(panel, "Level complete!", 60, FontStyles.Bold).color = new Color(0.6f, 1f, 0.7f);
            UIFactory.Label(panel, "Stay as long as you like.", 30);
            var row = UIFactory.Row(panel, 90);
            UIFactory.Button(row, "Return to hub", ReturnToHub, 38, UIFactory.SelectedColor);
        }

        public void ReturnToHub() => SceneFlow.ReturnToHub(levelIndex, IsComplete);
    }
}
