using UnityEngine;

namespace Razef.Characters
{
    /// <summary>A dead enemy's model, left behind to play its death animation. Counts unscaled time, because the last
    /// kill can open the end screen (timeScale 0), which would freeze a delayed Destroy.</summary>
    public class Corpse : MonoBehaviour
    {
        public float seconds = 1.8f;
        float elapsed;

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= seconds) Destroy(gameObject);
        }
    }
}
