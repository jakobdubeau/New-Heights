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
            var a = panelAnchor ? panelAnchor : transform;
            _panel = UIFactory.Panel("Hub Menu", null, a.position, a.rotation, new Vector2(1300, 1120));

            if (GameSession.PendingRatingLevel >= 0) ShowRating();
            else ShowMenu();
            BuildControls(a);

        }

        void BuildControls(Transform menuAnchor)
        {
            var pos = menuAnchor.position + menuAnchor.right * 1.05f + Vector3.down * 0.1f;
            var rot = menuAnchor.rotation * Quaternion.Euler(0, 32f, 0);
            var panel = UIFactory.Panel("Controls Panel", null, pos, rot, new Vector2(620, 600));
            UIFactory.Label(panel, "Controls", 52, FontStyles.Bold);
            UIFactory.Label(panel,
                "<b>Left stick</b>  walk\n" +
                "<b>Right stick</b>  snap turn, push forward to aim a teleport\n" +
                "<b>Grip</b>  grab and hold objects (release to drop)\n" +
                "<b>Trigger</b>  press buttons and menu options\n" +
                "<b>Menu button</b>  leave a level at any time\n\n" +
                "Follow the checklist in the top-left of your view.",
                28, FontStyles.Normal, TextAlignmentOptions.Left);
        }

        void ShowMenu(string message = null)
        {
            UIFactory.Clear(_panel);
            _exposureButtons.Clear();

            UIFactory.Label(_panel, "New Heights", 80, FontStyles.Bold);
            UIFactory.Label(_panel, message ?? "Leave any level at any time with the Menu button (Esc on keyboard).", 30)
                .color = message != null ? new Color(0.6f, 1f, 0.7f) : new Color(0.8f, 0.85f, 0.9f);

            UIFactory.Label(_panel, "Exposure", 34, FontStyles.Bold);
            var exposureRow = UIFactory.Row(_panel, 84);
            foreach (Exposure e in System.Enum.GetValues(typeof(Exposure)))
            {
                var exposure = e;
                _exposureButtons.Add(UIFactory.Button(exposureRow, e.ToString(), () => { GameSession.Exposure = exposure; ShowMenu(); }));
            }

            UIFactory.Label(_panel, "Railings", 34, FontStyles.Bold);
            var railRow = UIFactory.Row(_panel, 84);
            _railOn = UIFactory.Button(railRow, "On", () => { GameSession.Railings = true; ShowMenu(); });
            _railOff = UIFactory.Button(railRow, "Off", () => { GameSession.Railings = false; ShowMenu(); });

            UIFactory.Label(_panel, "Choose a level", 34, FontStyles.Bold);
            for (int i = 0; i < GameSession.Levels.Length; i++)
            {
                int index = i;
                var def = GameSession.Levels[i];
                var row = UIFactory.Row(_panel, 104);
                UIFactory.Button(row, $"{def.Title}   ({def.HeightFor(GameSession.Exposure):0} m)\n<size=26>{Status(i)}</size>", () => SceneFlow.LoadLevel(index), 36,
                    GameSession.Completed[i] ? UIFactory.SelectedColor : UIFactory.ButtonColor);
            }

            UIFactory.Label(_panel, "Tip: repeat a level until your discomfort rating drops, then raise the exposure or move to the next level.", 26)
                .color = new Color(0.7f, 0.75f, 0.8f);

            for (int i = 0; i < _exposureButtons.Count; i++)
                if (i == (int)GameSession.Exposure) UIFactory.SetButtonColor(_exposureButtons[i], UIFactory.SelectedColor);
            UIFactory.SetButtonColor(GameSession.Railings ? _railOn : _railOff, UIFactory.SelectedColor);
        }

        static string Status(int i)
        {
            string done = GameSession.Completed[i] ? "Completed" : GameSession.Attempts[i] > 0 ? "Attempted" : "Not tried yet";
            string rating = GameSession.Ratings[i] >= 0 ? $"  |  last discomfort {GameSession.Ratings[i]}/10" : "";
            return done + rating;
        }

        void ShowRating()
        {
            int level = GameSession.PendingRatingLevel;
            var def = GameSession.Levels[level];
            UIFactory.Clear(_panel);

            UIFactory.Label(_panel, GameSession.PendingRatingCompleted ? "Level complete!" : "Welcome back", 70, FontStyles.Bold);
            UIFactory.Label(_panel, $"How much discomfort did you feel during {def.Title}?", 40);
            UIFactory.Label(_panel, "0 = no discomfort     10 = extreme discomfort", 30).color = new Color(0.8f, 0.85f, 0.9f);

            for (int start = 0; start <= 10; start += 6)
            {
                var row = UIFactory.Row(_panel, 120);
                for (int v = start; v <= Mathf.Min(start + 5, 10); v++)
                {
                    int value = v;
                    var color = Color.Lerp(new Color(0.2f, 0.6f, 0.4f), new Color(0.7f, 0.25f, 0.2f), v / 10f);
                    UIFactory.Button(row, v.ToString(), () => SubmitRating(level, value), 52, color);
                }
            }

            var skipRow = UIFactory.Row(_panel, 84);
            UIFactory.Button(skipRow, "Skip", () => { GameSession.PendingRatingLevel = -1; ShowMenu(); });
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
