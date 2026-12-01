using UnityEngine;

namespace NewHeights
{
    public class ExposureRig : MonoBehaviour
    {
        public int levelIndex;
        public Transform below;
        public GameObject[] railings;

        public float Height { get; private set; }

        void Awake()
        {
            Height = GameSession.Levels[levelIndex].HeightFor(GameSession.Exposure);
            if (below) below.position = new Vector3(below.position.x, -Height, below.position.z);
            foreach (var r in railings)
                if (r) r.SetActive(GameSession.Railings);
        }
    }
}
