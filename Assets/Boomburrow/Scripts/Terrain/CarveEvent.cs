using UnityEngine;

namespace Boomburrow
{
    /// <summary>One terrain edit recorded for rebuilds and network replay.</summary>
    [System.Serializable]
    public struct CarveEvent
    {
        public float X;        // world-space center
        public float Y;
        public float Radius;
        public bool Additive;  // false = crater (remove), true = mound (build)

        public CarveEvent(float x, float y, float radius, bool additive)
        {
            X = x;
            Y = y;
            Radius = radius;
            Additive = additive;
        }

        public CarveEvent(Vector2 center, float radius, bool additive)
            : this(center.x, center.y, radius, additive) { }
    }
}
