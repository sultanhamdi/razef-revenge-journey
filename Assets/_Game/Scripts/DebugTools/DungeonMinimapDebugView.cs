using System.Collections.Generic;
using Razef.Core;
using Razef.PCG;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.DebugTools
{
    /// <summary>F1 debug minimap displaying the entire BSP dungeon layout, traps, doors, and live player position.</summary>
    public class DungeonMinimapDebugView : MonoBehaviour
    {
        const float MapDisplaySize = 220f;
        const float Margin = 20f;

        GameManager game;
        GameObject panel;
        RawImage mapImage;
        RectTransform playerDot;
        TMP_Text seedLabel;
        Texture2D mapTexture;
        BSPDungeonLayout renderedLayout;

        public bool IsVisible => panel != null && panel.activeSelf;
        public Texture2D MapTexture => mapTexture;

        public void Bind(GameManager gm)
        {
            game = gm;
            EnsureUI();
            AIDebugMode.Changed += OnDebugChanged;
            if (game != null && game.levelManager != null)
                game.levelManager.Loaded += OnLevelLoaded;
            OnDebugChanged(AIDebugMode.Enabled);
        }

        void OnDestroy()
        {
            AIDebugMode.Changed -= OnDebugChanged;
            if (game != null && game.levelManager != null)
                game.levelManager.Loaded -= OnLevelLoaded;
            if (mapTexture != null)
            {
                if (Application.isPlaying) Destroy(mapTexture);
                else DestroyImmediate(mapTexture);
            }
        }

        void OnDebugChanged(bool enabled)
        {
            if (panel == null) return;
            RefreshTextureIfNeeded();
            panel.SetActive(enabled && renderedLayout != null);
        }

        void OnLevelLoaded(Razef.Levels.LevelRoot _)
        {
            RefreshTextureIfNeeded();
            if (panel != null)
                panel.SetActive(AIDebugMode.Enabled && renderedLayout != null);
        }

        public void RefreshFromLayout(BSPDungeonLayout layout)
        {
            if (layout == null || layout.Grid == null) return;
            EnsureUI();
            renderedLayout = layout;

            int w = layout.Settings.mapWidth;
            int h = layout.Settings.mapHeight;
            if (mapTexture == null || mapTexture.width != w || mapTexture.height != h)
            {
                if (mapTexture != null)
                {
                    if (Application.isPlaying) Destroy(mapTexture);
                    else DestroyImmediate(mapTexture);
                }
                mapTexture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                mapImage.texture = mapTexture;
            }

            var deadEnds = new HashSet<Vector2Int>(layout.DeadEndTips);
            var pixels = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var cell = new Vector2Int(x, y);
                    Color c = layout.Grid[x, y] switch
                    {
                        TileType.Wall => new Color(0.05f, 0.07f, 0.08f, 0.85f),
                        TileType.Floor => new Color(0.30f, 0.36f, 0.40f, 0.95f),
                        TileType.Corridor => deadEnds.Contains(cell)
                            ? new Color(1.00f, 0.38f, 0.18f, 1.00f)
                            : new Color(0.45f, 0.52f, 0.56f, 0.95f),
                        TileType.Doorway => new Color(0.85f, 0.68f, 0.25f, 1.00f),
                        TileType.Start => new Color(0.28f, 0.80f, 0.45f, 1.00f),
                        TileType.Goal => new Color(0.88f, 0.25f, 0.25f, 1.00f),
                        TileType.Obstacle => new Color(0.14f, 0.16f, 0.18f, 1.00f),
                        _ => Color.black
                    };
                    pixels[y * w + x] = c;
                }
            }

            mapTexture.SetPixels(pixels);
            mapTexture.Apply();

            if (seedLabel != null)
                seedLabel.text = $"SEED {layout.Seed} · [0-6] LEVEL · [/] PREV/NEXT · [K] CLEAR";
        }

        void RefreshTextureIfNeeded()
        {
            if (game == null || game.levelManager == null || game.levelManager.dungeonGenerator == null) return;
            var layout = game.levelManager.dungeonGenerator.Layout;
            if (layout != null && layout != renderedLayout)
                RefreshFromLayout(layout);
        }

        void LateUpdate()
        {
            if (!IsVisible || renderedLayout == null || game == null || game.Player == null || playerDot == null)
                return;

            float ts = renderedLayout.Settings.tileSize;
            float nx = game.Player.transform.position.x / (renderedLayout.Settings.mapWidth * ts);
            float ny = game.Player.transform.position.z / (renderedLayout.Settings.mapHeight * ts);

            playerDot.anchorMin = new Vector2(Mathf.Clamp01(nx), Mathf.Clamp01(ny));
            playerDot.anchorMax = playerDot.anchorMin;
            playerDot.anchoredPosition = Vector2.zero;
        }

        void EnsureUI()
        {
            if (panel != null) return;

            var canvasGo = new GameObject("DebugMinimapCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            panel = new GameObject("MinimapPanel");
            panel.transform.SetParent(canvasGo.transform, false);
            var panelRt = panel.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(1f, 0f);
            panelRt.anchorMax = new Vector2(1f, 0f);
            panelRt.pivot = new Vector2(1f, 0f);
            panelRt.anchoredPosition = new Vector2(-Margin, Margin);
            panelRt.sizeDelta = new Vector2(MapDisplaySize + 64f, MapDisplaySize + 40f);

            var bg = panel.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.05f, 0.06f, 0.88f);

            var mapGo = new GameObject("MapTexture");
            mapGo.transform.SetParent(panel.transform, false);
            var mapRt = mapGo.AddComponent<RectTransform>();
            mapRt.anchorMin = new Vector2(0.5f, 1f);
            mapRt.anchorMax = new Vector2(0.5f, 1f);
            mapRt.pivot = new Vector2(0.5f, 1f);
            mapRt.anchoredPosition = new Vector2(0f, -8f);
            mapRt.sizeDelta = new Vector2(MapDisplaySize, MapDisplaySize);
            mapImage = mapGo.AddComponent<RawImage>();

            var dotGo = new GameObject("PlayerMarker");
            dotGo.transform.SetParent(mapGo.transform, false);
            playerDot = dotGo.AddComponent<RectTransform>();
            playerDot.sizeDelta = new Vector2(8f, 8f);
            var dotImg = dotGo.AddComponent<Image>();
            dotImg.color = new Color(0.35f, 0.95f, 1f, 1f);

            var labelGo = new GameObject("SeedLabel");
            labelGo.transform.SetParent(panel.transform, false);
            var labelRt = labelGo.AddComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(1f, 0f);
            labelRt.pivot = new Vector2(0.5f, 0f);
            labelRt.anchoredPosition = new Vector2(0f, 4f);
            labelRt.sizeDelta = new Vector2(-12f, 22f);
            seedLabel = labelGo.AddComponent<TextMeshProUGUI>();
            seedLabel.fontSize = 11f;
            seedLabel.alignment = TextAlignmentOptions.Center;
            seedLabel.color = new Color(0.75f, 0.82f, 0.78f, 1f);

            panel.SetActive(false);
        }
    }
}

