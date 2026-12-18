using UnityEngine;

namespace PlantGrowth.UI
{
    /// <summary>Runtime bookkeeping for the in-flight <see cref="UIScreenRouter"/> transition on one routed root.</summary>
    [DisallowMultipleComponent]
    public sealed class UIScreenRouteState : MonoBehaviour
    {
        public Coroutine Running;
        public MonoBehaviour RunningHost;
        public bool HasTarget;
        public bool Target;
        public bool HasBaseAnchoredPos;
        public Vector2 BaseAnchoredPos;
    }
}
