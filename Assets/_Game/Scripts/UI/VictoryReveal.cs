using TMPro;
using UnityEngine;

namespace Razef.UI
{
    /// <summary>
    /// Victory "Fajar Emas" sequence (spec 2026-10-17 §5.2), on unscaled time: crest, title stamp, then banner, epitaph,
    /// plaque (counting up), build and buttons rise in. Rays turn and the title shine sweeps for as long as the screen
    /// is up. <see cref="Skip"/> jumps to the end; the buttons only accept input once <see cref="Done"/>.
    /// </summary>
    public class VictoryReveal : MonoBehaviour
    {
        const float CrestAt = 0.10f, TitleAt = 0.35f, TitleFor = 0.70f;
        const float BannerAt = 1.00f, EpitaphAt = 1.20f, PlaqueAt = 1.50f, BuildAt = 1.70f, ButtonsAt = 2.00f;
        const float FadeFor = 0.60f, Rise = 14f, CountFrom = 1.50f, CountTo = 2.30f, End = 2.60f;
        const float RaysDegPerSecond = 360f / 40f, ShineFirst = 1.10f, ShinePeriod = 3.20f, ShineFor = 0.90f;

        public UiTheme theme;
        public RectTransform rays;
        public CanvasGroup crest, banner, epitaph, plaque, build, buttons;
        public RectTransform titleRoot;
        public TMP_Text title, timeValue, killValue;
        public MenuButtonItem retryItem, mainMenuItem;
        public MenuList menu;

        CanvasGroup[] groups;
        Vector2[] basePositions;
        float time = -1f, seconds;
        int kills;

        public bool Done { get; private set; }

        public void Play(float playSeconds, int killCount)
        {
            seconds = playSeconds;
            kills = killCount;
            CacheBases();
            time = 0f;
            Done = false;
            retryItem.interactable = mainMenuItem.interactable = false;
            menu.Refresh();
            Apply(0f);
        }

        public void Skip()
        {
            if (Done) return;
            time = End;
            Apply(End);
            Finish();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (rays != null) rays.Rotate(0f, 0f, -RaysDegPerSecond * dt);
            if (time < 0f) return;
            time += dt;
            if (!Done)
            {
                Apply(time);
                if (time >= End) Finish();
            }
        }

        void LateUpdate()
        {
            if (time >= 0f) Shine(time);
        }

        void Finish()
        {
            Done = true;
            retryItem.interactable = mainMenuItem.interactable = true;
            menu.SelectFirst();
        }

        void CacheBases()
        {
            if (groups != null) return;
            groups = new[] { crest, banner, epitaph, plaque, build, buttons };
            basePositions = new Vector2[groups.Length];
            for (int i = 0; i < groups.Length; i++) basePositions[i] = ((RectTransform)groups[i].transform).anchoredPosition;
        }

        /// <summary>The state at <paramref name="t"/> seconds into the sequence (pure layout and alpha).</summary>
        void Apply(float t)
        {
            float[] starts = { CrestAt, BannerAt, EpitaphAt, PlaqueAt, BuildAt, ButtonsAt };
            for (int i = 0; i < groups.Length; i++)
            {
                float k = Mathf.Clamp01((t - starts[i]) / FadeFor);
                float e = 1f - (1f - k) * (1f - k);
                groups[i].alpha = e;
                ((RectTransform)groups[i].transform).anchoredPosition = basePositions[i] + new Vector2(0f, -Rise * (1f - e));
            }

            float s = Mathf.Clamp01((t - TitleAt) / TitleFor);
            titleRoot.localScale = Vector3.one * (s >= 1f ? 1f : Mathf.LerpUnclamped(1.9f, 1f, BackOut(s)));
            title.alpha = Mathf.Clamp01(s * 2.5f);

            float c = Mathf.Clamp01((t - CountFrom) / (CountTo - CountFrom));
            timeValue.text = RunText.Clock(seconds * c);
            killValue.text = Mathf.RoundToInt(kills * c).ToString();
        }

        static float BackOut(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        /// <summary>Gold vertical gradient per letter, plus a bright band sweeping left to right every 3.2 s.</summary>
        void Shine(float t)
        {
            if (title == null || theme == null) return;
            title.ForceMeshUpdate();
            var info = title.textInfo;
            int n = info.characterCount;
            if (n == 0) return;
            float band = -1f;
            if (t >= ShineFirst)
            {
                float local = (t - ShineFirst) % ShinePeriod;
                if (local < ShineFor) band = local / ShineFor * (n + 2f) - 1f;
            }
            Color32 top = theme.goldHi, bottom = theme.goldDeep, flash = Color.white;
            for (int i = 0; i < n; i++)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                float glint = band < -0.5f ? 0f : Mathf.Clamp01(1f - Mathf.Abs(i - band) / 1.5f);
                byte a = (byte)(title.alpha * 255f);
                Color32 hi = Color32.Lerp(top, flash, glint * 0.85f), lo = Color32.Lerp(bottom, top, glint * 0.6f);
                hi.a = lo.a = a;
                var colors = info.meshInfo[ch.materialReferenceIndex].colors32;
                int v = ch.vertexIndex;
                colors[v] = lo;     // bottom-left
                colors[v + 1] = hi; // top-left
                colors[v + 2] = hi; // top-right
                colors[v + 3] = lo; // bottom-right
            }
            title.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }
    }
}
