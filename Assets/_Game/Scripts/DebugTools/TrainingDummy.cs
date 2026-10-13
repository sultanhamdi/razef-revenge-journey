using Razef.Combat;
using UnityEngine;

namespace Razef.DebugTools
{
    /// <summary>Stationary enemy-team target for checking weapon hits.</summary>
    [RequireComponent(typeof(Health))]
    public class TrainingDummy : MonoBehaviour
    {
        public float maxHP = 1000f;

        void Awake() => GetComponent<Health>().Initialize(maxHP);
    }
}
