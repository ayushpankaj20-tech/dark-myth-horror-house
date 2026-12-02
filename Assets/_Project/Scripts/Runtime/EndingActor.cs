using UnityEngine;

namespace HH
{
    /// <summary>A character shown in the true-ending cinematic (hidden until then). The camera circles it while it dances.</summary>
    public class EndingActor : MonoBehaviour
    {
        public int order;
        public float radius = 3f, height = 1.8f, lookHeight = 1.3f, seconds = 8f;
        public Color lightColor = new Color(1f, 0.85f, 0.65f);
    }
}
