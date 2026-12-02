using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NewHeights
{
    public class HubMenu : MonoBehaviour
    {
        public Transform panelAnchor;

        RectTransform _panel;
        readonly List<Button> _exposureButtons = new List<Button>();
        Button _railOn, _railOff;

        void Start()
        {
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
                if (canvas.name == "Complete Panel" && canvas.transform.parent == null)
                    Destroy(canvas.gameObject);

            var a = panelAnchor ? panelAnchor : transform;
            _panel = UIFactory.Panel("Hub Menu", null, a.position, a.rotation, new Vector2(1300, 1120));

            if (GameSession.PendingRatingLevel >= 0) ShowRating();
            else ShowMenu();
            BuildControls(a);

        }

        void BuildControls(Transform menuAnchor)
        {
            var pos = menuAnchor.position + menuAnchor.right * 0.98f + Vector3.down * 0.05f;
            var rot = menuAnchor.rotation * Quaternion.Euler(0, 28f, 0);
            var panel = UIFactory.Panel("Controls Panel", null, pos, rot, new Vector2(640, 600), false);
            UIFactory.Title(panel, "Controls", 46);
            UIFactory.Divider(panel);
            UIFactory.Label(panel,
                Key("Left stick", "walk") +
                Key("Right stick", "turn, push forward to teleport") +
                Key("Grip", "grab and hold") +
                Key("Trigger", "press buttons") +
                Key("Menu button", "leave a level"),
                28, FontStyles.Normal, TextAlignmentOptions.Left);
            UIFactory.Muted(panel, "Your tasks are listed in the top-left of your view.", 24, TextAlignmentOptions.Left);
        }

        static string Key(string key, string action) => $"<color={UIFactory.AccentHex}><b>{key}</b></color>   {action}\n";

        void ShowMenu(string message = null)
        {
            UIFactory.Clear(_panel);
            _exposureButtons.Clear();

            UIFactory.Title(_panel, "New Heights", 72);
            var sub = UIFactory.Muted(_panel, message ?? "Leave any level at any time with the Menu button (Esc on keyboard).", 26);
            if (message != null) sub.color = UIFactory.AccentColor;
            UIFactory.Divider(_panel);

            UIFactory.Section(_panel, "Exposure");
            var exposureRow = UIFactory.Row(_panel, 78);
            foreach (Exposure e in System.Enum.GetValues(typeof(Exposure)))
            {
                var exposure = e;
                _exposureButtons.Add(UIFactory.Button(exposureRow, e.ToString(), () => { GameSession.Exposure = exposure; ShowMenu(); }, 32));
            }

            UIFactory.Section(_panel, "Railings");
            var railRow = UIFactory.Row(_panel, 78);
            _railOn = UIFactory.Button(railRow, "On", () => { GameSession.Railings = true; ShowMenu(); }, 32);
            _railOff = UIFactory.Button(railRow, "Off", () => { GameSession.Railings = false; ShowMenu(); }, 32);

            UIFactory.Section(_panel, "Levels");
            for (int i = 0; i < GameSession.Levels.Length; i++)
            {
                int index = i;
                var def = GameSession.Levels[i];
                var row = UIFactory.Row(_panel, 108);
                string check = GameSession.Completed[i] ? $"   <color={UIFactory.AccentHex}><size=26>completed</size></color>" : "";
                UIFactory.Button(row, $"{def.Title}<size=26><color={UIFactory.MutedHex}>   {def.HeightFor(GameSession.Exposure):0} m</color></size>{check}\n<size=24><color={UIFactory.MutedHex}>{Status(i)}</color></size>",
                    () => SceneFlow.LoadLevel(index), 34, null, TextAlignmentOptions.Left);
            }

            UIFactory.Muted(_panel, "Repeat a level until your discomfort drops, then raise the exposure or move on.", 24);

            for (int i = 0; i < _exposureButtons.Count; i++)
                if (i == (int)GameSession.Exposure) UIFactory.SetButtonColor(_exposureButtons[i], UIFactory.SelectedColor);
            UIFactory.SetButtonColor(GameSession.Railings ? _railOn : _railOff, UIFactory.SelectedColor);
        }

        static string Status(int i)
        {
            if (GameSession.Attempts[i] == 0) return "Not tried yet";
            string rating = GameSession.Ratings[i] >= 0 ? $"Last discomfort {GameSession.Ratings[i]}/10" : "No rating yet";
            return $"{rating}   ·   {GameSession.Attempts[i]} attempt{(GameSession.Attempts[i] == 1 ? "" : "s")}";
        }

        void ShowRating()
        {
            int level = GameSession.PendingRatingLevel;
            var def = GameSession.Levels[level];
            UIFactory.Clear(_panel);

            UIFactory.Title(_panel, GameSession.PendingRatingCompleted ? "Level complete" : "Welcome back", 64);
            UIFactory.Divider(_panel);
            UIFactory.Label(_panel, $"How much discomfort did you feel during {def.Title.Substring(def.Title.IndexOf(' ') + 1)}?", 36);
            UIFactory.Muted(_panel, "0 = none          10 = extreme", 26);

            for (int start = 0; start <= 10; start += 6)
            {
                var row = UIFactory.Row(_panel, 112);
                for (int v = start; v <= Mathf.Min(start + 5, 10); v++)
                {
                    int value = v;
                    var color = v <= 5
                        ? Color.Lerp(new Color(0.22f, 0.55f, 0.48f), new Color(0.62f, 0.55f, 0.28f), v / 5f)
                        : Color.Lerp(new Color(0.62f, 0.55f, 0.28f), new Color(0.68f, 0.32f, 0.3f), (v - 5) / 5f);
                    UIFactory.Button(row, v.ToString(), () => SubmitRating(level, value), 48, color);
                }
            }

            var skipRow = UIFactory.Row(_panel, 72);
            UIFactory.Button(skipRow, "Skip", () => { GameSession.PendingRatingLevel = -1; ShowMenu(); }, 30);
        }

        void SubmitRating(int level, int value)
        {
            int previous = GameSession.Ratings[level];
            GameSession.Ratings[level] = value;
            GameSession.PendingRatingLevel = -1;

            string msg;
            if (previous >= 0 && value < previous) msg = $"Your discomfort went down from {previous} to {value}. That is real progress!";
            else if (previous >= 0 && value > previous) msg = $"Discomfort {value}/10 (was {previous}). That's okay, try a lower exposure or repeat the level.";
            else if (value <= 3 && GameSession.Completed[level]) msg = $"Discomfort {value}/10. You're ready for more exposure or the next level!";
            else msg = $"Discomfort {value}/10 recorded. Repeat the level whenever you're ready.";
            ShowMenu(msg);
        }
    }
}
