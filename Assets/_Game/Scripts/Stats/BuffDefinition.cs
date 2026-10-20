using UnityEngine;

namespace Razef.Stats
{
    [CreateAssetMenu(menuName = "Razef/Buff Definition", fileName = "Buff_")]
    public class BuffDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public Sprite icon;
        public string benefitText;
        public string tradeoffText;
        [Tooltip("Special effect (not a number) — never offered again once owned.")]
        public bool isUniqueEffect;
        public StatModifier[] modifiers = new StatModifier[0];
    }
}
