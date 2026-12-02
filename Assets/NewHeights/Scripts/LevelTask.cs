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
            var hud = UIFactory.Panel("Level HUD", null, Vector3.zero, Quaternion.identity, new Vector2(720, 300), false);
            hud.GetComponent<Image>().color = new Color(0.06f, 0.08f, 0.11f, 0.78f);
            var layout = hud.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 22, 24);
            layout.spacing = 10;

            float h = def.HeightFor(GameSession.Exposure);
            UIFactory.Label(hud, $"{def.Title}  <size=24><color={UIFactory.MutedHex}>{h:0} m</color></size>", 34, FontStyles.Bold, TextAlignmentOptions.Left);
            UIFactory.Divider(hud);
            _checklist = UIFactory.Label(hud, "", 26, FontStyles.Normal, TextAlignmentOptions.Left);
            _checklist.lineSpacing = 14;
            _footer = UIFactory.Muted(hud, "Menu / Esc  leave level", 21, TextAlignmentOptions.Left);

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
                    detail = $"  <color={UIFactory.AccentHex}>{goals[0].GazeTime:0.0} / {goals[0].gazeSeconds:0} s</color>";
                else if (!all && goals.Length > 1)
                    detail = $"  <color={UIFactory.AccentHex}>{done} / {goals.Length}</color>";
                sb.AppendLine(all
                    ? $"<color={UIFactory.AccentHex}>•</color>  <color={UIFactory.MutedHex}><s>{group.Key}</s></color>"
                    : $"<color={UIFactory.MutedHex}>•</color>  {group.Key}{detail}");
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
            _footer.text = $"<color={UIFactory.AccentHex}>Level complete</color>   Menu / Esc  return to hub";
            ShowCompletePanel(cam);
        }

        void ShowCompletePanel(Camera cam)
        {
            if (!cam) return;
            var fwd = cam.transform.forward;
            fwd.y = 0;
            fwd = fwd.sqrMagnitude < 0.01f ? Vector3.forward : fwd.normalized;
            var pos = cam.transform.position + fwd * 1.3f + Vector3.down * 0.15f;
            var panel = UIFactory.Panel("Complete Panel", null, pos, Quaternion.LookRotation(fwd), new Vector2(720, 300));
            UIFactory.Title(panel, "Level complete", 56).color = UIFactory.AccentColor;
            UIFactory.Muted(panel, "Take a moment to look around. Return whenever you are ready.", 26);
            var row = UIFactory.Row(panel, 84);
            UIFactory.Button(row, "Return to hub", ReturnToHub, 34, UIFactory.SelectedColor);
        }

        public void ReturnToHub() => SceneFlow.ReturnToHub(levelIndex, IsComplete);
    }
}
