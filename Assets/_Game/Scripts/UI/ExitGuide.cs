using System.Collections.Generic;
using Razef.Core;
using Razef.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>One active trail, from the unlocked exit through each bend to the next room.</summary>
    sealed class ExitGuide
    {
        static readonly Color Mint = new Color(0.34f, 1f, 0.85f);
        readonly RectTransform dial;
        readonly TMP_Text label;
        readonly List<Vector3> route = new List<Vector3>();
        Transform trail;
        Transform exit;

        public ExitGuide(Transform hud, TMP_Text template)
        {
            label = Object.Instantiate(template, hud, false);
            label.name = "NextLevel";
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 20f;
            label.color = Mint;
            label.raycastTarget = false;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(18f, -32f);
            rect.sizeDelta = new Vector2(126f, 36f);
            dial = new GameObject("Bearing", typeof(RectTransform)).GetComponent<RectTransform>();
            dial.SetParent(rect, false);
            dial.anchoredPosition = new Vector2(-68f, 0f);
            for (int i = 0; i < 2; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var bar = new GameObject("Chevron", typeof(Image)).GetComponent<Image>();
                    bar.transform.SetParent(dial, false);
                    bar.raycastTarget = false;
                    bar.color = i == 0 ? Mint : template.color;
                    bar.rectTransform.sizeDelta = new Vector2(15f, 4f);
                    bar.rectTransform.anchoredPosition = new Vector2(side * 5f, 5f - i * 10f);
                    bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -side * 43f);
                    bar.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1f, -2f);
                }
            }
        }

        public void Refresh(GameManager game, bool show)
        {
            if (label.gameObject.activeSelf != show) label.gameObject.SetActive(show);
            if (trail != null && trail.gameObject.activeSelf != show) trail.gameObject.SetActive(show);
            if (!show) return;

            var level = game.Flow.LevelIndex;
            var door = game.levelManager.Rooms[level].exitDoor.transform;
            if (exit != door || trail == null)
            {
                if (trail != null) Object.Destroy(trail.gameObject);
                exit = door;
                label.text = $"LEVEL {level + 1}";
                var next = game.levelManager.Rooms[level + 1];
                var layout = game.levelManager.dungeonGenerator.Layout;
                route.Clear();
                route.Add(exit.position);
                foreach (var cell in layout.CorridorPaths[level])
                    route.Add(layout.GridToWorldCenter(cell.x, cell.y));
                route.Add(next.entranceDoor.transform.position);
                route.Add(next.playerSpawn.position);
                trail = new GameObject("ExitTrail").transform;
                trail.SetParent(exit, false);
                var visual = game.Player.GetComponent<PlayerWeaponVisual>();
                if (visual != null && visual.TrailMaterial != null)
                {
                    Mark(exit.position - exit.forward * 3.4f, exit.forward, visual.TrailMaterial);
                    for (int i = 0; i < route.Count - 1; i++)
                        Mark(route[i], route[i + 1] - route[i], visual.TrailMaterial);
                }
            }

            var player = game.Player.transform;
            var offset = Target(route, player.position) - player.position;
            var camera = game.Player.Controller.AimCamera;
            float yaw = camera != null ? camera.transform.eulerAngles.y : player.eulerAngles.y;
            dial.localRotation = Quaternion.Euler(0f, 0f, yaw - Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg);
        }

        internal static Vector3 Target(List<Vector3> points, Vector3 player)
        {
            player.y = 0f;
            if (Vector3.Dot(player - points[0], points[1] - points[0]) < -1f) return points[0];
            float closest = float.PositiveInfinity;
            var target = points[0];
            for (int i = 1; i < points.Count; i++)
            {
                var a = points[i - 1];
                var segment = points[i] - a;
                float t = Mathf.Clamp01(Vector3.Dot(player - a, segment) / segment.sqrMagnitude);
                float distance = (player - a - segment * t).sqrMagnitude;
                if (distance > closest) continue;
                closest = distance;
                target = points[t > 0.84f && i + 1 < points.Count ? i + 1 : i];
            }
            return target;
        }

        void Mark(Vector3 point, Vector3 direction, Material material)
        {
            var facing = Quaternion.LookRotation(direction);
            for (int i = 0; i < 2; i++)
            {
                var line = new GameObject("Waymark").AddComponent<LineRenderer>();
                line.transform.SetParent(trail, false);
                line.transform.SetPositionAndRotation(point + Vector3.up * 0.045f
                    - direction.normalized * (0.46f * i), facing * Quaternion.Euler(90f, 0f, 0f));
                line.sharedMaterial = material;
                line.useWorldSpace = false;
                line.alignment = LineAlignment.TransformZ;
                line.widthMultiplier = 0.115f;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.startColor = line.endColor = i == 0 ? Mint : new Color(0.95f, 0.78f, 0.39f);
                line.positionCount = 3;
                line.SetPosition(0, new Vector3(-0.62f, 0f));
                line.SetPosition(1, new Vector3(0f, 0.4f));
                line.SetPosition(2, new Vector3(0.62f, 0f));
            }
        }
    }
}
