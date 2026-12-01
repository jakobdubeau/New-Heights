using UnityEngine;

namespace NewHeights
{
    public class ExposureRig : MonoBehaviour
    {
        public int levelIndex;
        public Transform below;
        public GameObject[] railings;
        public Vector2 windVolume = new Vector2(0.12f, 0.75f);

        public float Height { get; private set; }

        void Awake()
        {
            Height = GameSession.Levels[levelIndex].HeightFor(GameSession.Exposure);
            if (below) below.position = new Vector3(below.position.x, -Height, below.position.z);
            foreach (var r in railings)
                if (r) r.SetActive(GameSession.Railings);
        }

        void Start()
        {
            float k = Mathf.Clamp01(Height / 250f);
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = ProceduralAudio.Wind;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = Mathf.Lerp(windVolume.x, windVolume.y, k);
            src.pitch = Mathf.Lerp(0.9f, 1.15f, k);
            src.Play();
        }
    }
}
