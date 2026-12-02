using UnityEngine;
using UnityEngine.AI;

namespace HH
{
    /// <summary>Shared helpers for the two enemies: sight, doors, floors, safe rooms.</summary>
    public static class EnemyUtil
    {
        public const float BasementY = -1.5f;
        public static bool InBasement(Vector3 p) => p.y < BasementY;
        public static bool InSafeRoom(Vector3 p) => SafeZone.Contains(p + Vector3.up);
        public static bool Paused => GameMenu.AnyOpen || Ending.Playing || (DayManager.Instance && (DayManager.Instance.Busy || DayManager.Instance.GameOver));

        /// <summary>Can this eye see the player? (not hidden, in range, in the view cone, nothing solid in between)</summary>
        public static bool CanSee(Vector3 eye, Vector3 forward, float range, float fov)
        {
            var pc = PlayerController.Instance;
            if (!pc || pc.IsHidden) return false;
            Vector3 target = pc.cameraRoot.position - Vector3.up * 0.25f;
            Vector3 to = target - eye;
            float d = to.magnitude;
            if (d > range) return false;
            if (d > 1.5f && Vector3.Angle(forward, to) > fov * 0.5f) return false;
            return !Physics.Raycast(eye, to / d, d - 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        public static string WhyNot(Vector3 eye, Vector3 forward, float range, float fov)
        {
            var pc = PlayerController.Instance;
            if (!pc) return "no player";
            if (pc.IsHidden) return "hidden";
            Vector3 target = pc.cameraRoot.position - Vector3.up * 0.25f;
            Vector3 to = target - eye; float d = to.magnitude;
            if (d > range) return $"too far {d:0.0}>{range:0.0}";
            float ang = Vector3.Angle(forward, to);
            if (d > 1.5f && ang > fov * 0.5f) return $"outside cone {ang:0}";
            if (Physics.Raycast(eye, to / d, out var hit, d - 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return $"blocked by {hit.collider.name} at {hit.distance:0.0}";
            return "SEES";
        }

        /// <summary>Opens unlocked closed doors right in front of the enemy.</summary>
        public static void OpenDoorsAhead(Transform t, float reach = 1.1f)
        {
            foreach (var c in Physics.OverlapSphere(t.position + Vector3.up * 1f + t.forward * 0.6f, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var door = c.GetComponentInParent<Door>();
                if (door && !door.IsOpen && !door.isLocked) door.SetOpen(true, t.position);
            }
        }

        /// <summary>Closest point on the NavMesh (or the point itself).</summary>
        public static Vector3 OnMesh(Vector3 p, float maxDist = 3f) => NavMesh.SamplePosition(p, out var hit, maxDist, NavMesh.AllAreas) ? hit.position : p;

        public static float DistToPlayer(Vector3 p)
        {
            var pc = PlayerController.Instance;
            return pc ? Vector3.Distance(p, pc.transform.position) : 999f;
        }
    }
}
