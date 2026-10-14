using Razef.Core;
using TMPro;
using UnityEngine;

namespace Razef.UI
{
    /// <summary>"[E] ALTAR GRIMOIRE" in a small brass frame while the player stands at an available altar.</summary>
    public class InteractPromptView : MonoBehaviour
    {
        public GameObject root;
        public TMP_Text label;

        GameManager game;

        public void Bind(GameManager gm) => game = gm;

        void LateUpdate()
        {
            var altar = game != null && game.levelManager.Current != null ? game.levelManager.Current.altar : null;
            bool show = altar != null && game.Flow.AltarAvailable && altar.PlayerInRange;
            if (root.activeSelf != show) root.SetActive(show);
        }
    }
}
