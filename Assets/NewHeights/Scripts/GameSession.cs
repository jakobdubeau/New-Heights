namespace NewHeights
{
    public enum Exposure { Low = 0, Medium = 1, High = 2 }

    public class LevelDef
    {
        public string Scene;
        public string Title;
        public string Task;
        public float[] Heights;

        public float HeightFor(Exposure e) => Heights[(int)e];
    }

    public static class GameSession
    {
        public const string HubScene = "Hub";

        public static readonly LevelDef[] Levels =
        {
            new LevelDef { Scene = "L1_Balcony",    Title = "1. The Balcony",       Task = "Place the 3 flower pots on the planters at the edge of the balcony.", Heights = new[] { 4f, 8f, 15f } },
            new LevelDef { Scene = "L2_Bridge",     Title = "2. The Canyon Bridge", Task = "Cross the bridge, collect the 3 glowing tokens and ring the bell on the far side.", Heights = new[] { 20f, 40f, 80f } },
            new LevelDef { Scene = "L3_Skyscraper", Title = "3. The Skyscraper",    Task = "Walk out on the beam, grab the toolbox at the end and bring it back to the table on the roof.", Heights = new[] { 60f, 120f, 250f } },
        };

        public static Exposure Exposure = Exposure.Low;
        public static bool Railings = true;

        public static readonly bool[] Completed = new bool[3];
        public static readonly int[] Ratings = { -1, -1, -1 };
        public static readonly int[] Attempts = new int[3];

        public static int PendingRatingLevel = -1;
        public static bool PendingRatingCompleted;
    }
}
