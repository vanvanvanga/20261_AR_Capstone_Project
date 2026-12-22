using System;
using UnityEngine;

namespace PlantGrowth.UI
{
    /// <summary>Runtime bookkeeping for the in-flight <see cref="UIScreenRouter"/> transition on one routed root.</summary>
    [DisallowMultipleComponent]
    public sealed class UIScreenRouteState : MonoBehaviour
    {
        [NonSerialized] public Coroutine Running;
        [NonSerialized] public MonoBehaviour RunningHost;
        [NonSerialized] public bool HasTarget;
        [NonSerialized] public bool Target;
        [NonSerialized] public bool HasBaseAnchoredPos;
        [NonSerialized] public Vector2 BaseAnchoredPos;
    }
}