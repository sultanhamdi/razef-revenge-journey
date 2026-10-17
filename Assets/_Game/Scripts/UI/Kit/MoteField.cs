using UnityEngine;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>Glowing potion motes drifting up behind the menu (spec §5.1). Unscaled time, so they keep
    /// moving while the game is paused.</summary>
    public class MoteField : MonoBehaviour
    {
        public RectTransform area;
        public Sprite mote;
        public Color color = new Color(0.5f, 0.84f, 0.68f, 0.7f);
        public int count = 8;
        public Vector2 sizeRange = new Vector2(7f, 13f);
        [Tooltip("Spawn columns as a fraction of the area width.")] public Vector2 xRange = new Vector2(0.45f, 0.95f);

        Image[] images;
        float[] age, life, rise;
        // Normalized to the area, so motes spawned before the canvas scaler has sized it still land right.
        Vector2[] origin;

        void OnEnable()
        {
            if (area == null) area = (RectTransform)transform;
            if (images == null) Create();
            for (int i = 0; i < images.Length; i++) Respawn(i, Random.value);
        }

        void Update()
        {
            if (images == null) return;
            float dt = Time.unscaledDeltaTime;
            var size = area.rect.size;
            for (int i = 0; i < images.Length; i++)
            {
                age[i] += dt;
                if (age[i] >= life[i]) Respawn(i, 0f);
                float p = age[i] / life[i];
                float fade = p < 0.15f ? p / 0.15f : p > 0.7f ? (1f - p) / 0.3f : 1f;
                var c = color;
                c.a *= Mathf.Clamp01(fade);
                images[i].color = c;
                images[i].rectTransform.anchoredPosition = Vector2.Scale(origin[i], size) + new Vector2(0f, rise[i] * p);
            }
        }

        void Create()
        {
            images = new Image[count];
            age = new float[count];
            life = new float[count];
            rise = new float[count];
            origin = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Mote", typeof(RectTransform));
                go.transform.SetParent(area, false);
                var img = go.AddComponent<Image>();
                img.sprite = mote;
                img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0.5f);
                float s = Random.Range(sizeRange.x, sizeRange.y);
                rt.sizeDelta = new Vector2(s, s);
                images[i] = img;
            }
        }

        /// <summary>New random column at 45–95% of the width; <paramref name="phase"/> starts it part-way.</summary>
        void Respawn(int i, float phase)
        {
            life[i] = Random.Range(6f, 9f);
            rise[i] = Random.Range(120f, 200f);
            origin[i] = new Vector2(Random.Range(xRange.x, xRange.y), Random.Range(0.08f, 0.7f));
            age[i] = phase * life[i];
        }
    }
}
