using UnityEngine;
using UnityEngine.AI;

namespace HH
{
    /// <summary>
    /// Hinged door. Put this on the hinge pivot; the panel is a child with a collider.
    /// Doors make sounds but never alert the enemies.
    /// </summary>
    public class Door : MonoBehaviour, IInteractable
    {
        public string doorName = "door";
        public bool isLocked;
        public string requiredItemId = "";
        [Tooltip("Locked with a bolt that can only be slid open from one side.")]
        public bool boltedFromInside;
        [Tooltip("World direction pointing INTO the room that has the bolt.")]
        public Vector3 insideDirection = Vector3.forward;
        [Tooltip("Unlocks by itself once this story flag is set (e.g. library_open).")]
        public string requiredFlag = "";
        public bool consumeKey;
        [TextArea] public string lockedMessage = "It's locked.";
        public float openAngle = 95f;
        public float speed = 2.5f;
        public bool startOpen;
        [Tooltip("Always swing to the openAngle side (cabinet doors), instead of away from the player.")]
        public bool fixedSwing;

        float t, baseYaw, swingSign = 1f;
        bool open;

        public bool IsOpen => open;
        NavMeshObstacle obstacle;   // carves the enemies' NavMesh while the door is locked

        void Awake()
        {
            baseYaw = transform.localEulerAngles.y;
            swingSign = openAngle < 0f ? -1f : 1f;
            obstacle = GetComponent<NavMeshObstacle>();
            open = startOpen;
            t = open ? 1f : 0f;
            Apply();
        }

        bool PlayerHasKey => !string.IsNullOrEmpty(requiredItemId) && Inventory.Instance && Inventory.Instance.Has(requiredItemId);
        Vector3 SoundPos => transform.position + Vector3.up * 1.2f;

        bool OnBoltSide(Vector3 p) => Vector3.Dot(p - (transform.position + transform.right * 0.6f), insideDirection) > 0f;

        public string GetPrompt(Interactor interactor)
        {
            if (isLocked && boltedFromInside)
                return OnBoltSide(interactor.transform.position) ? "[E] Slide the bolt open" : $"[E] Try {doorName}";
            if (isLocked) return PlayerHasKey ? $"[E] Unlock {doorName}" : $"[E] Try {doorName}";
            return open ? $"[E] Close {doorName}" : $"[E] Open {doorName}";
        }

        public void Interact(Interactor interactor)
        {
            if (isLocked && boltedFromInside)
            {
                if (OnBoltSide(interactor.transform.position))
                {
                    isLocked = false;
                    SFX.Play("door_unlock", SoundPos, 0.9f);
                    HUD.Toast("The bolt slides back.");
                }
                else
                {
                    SFX.Play("door_locked", SoundPos, 0.8f);
                    HUD.Toast(lockedMessage);
                }
                return;
            }
            if (isLocked)
            {
                if (PlayerHasKey)
                {
                    string keyName = Inventory.Instance.NameOf(requiredItemId);
                    isLocked = false;
                    if (consumeKey) Inventory.Instance.Remove(requiredItemId);
                    SFX.Play("door_unlock", SoundPos, 0.9f);
                    HUD.Toast($"Unlocked with {keyName}.");
                }
                else
                {
                    SFX.Play("door_jiggle", SoundPos, 0.8f);
                    HUD.Toast(lockedMessage);
                }
                return;
            }
            SetOpen(!open, interactor.transform.position);
        }

        public void SetOpen(bool value) => SetOpen(value, null);

        /// <summary>Opens away from 'from' (the player) so the door never swings into them.</summary>
        public void SetOpen(bool value, Vector3? from)
        {
            if (value == open) return;
            if (value && from.HasValue && t <= 0.001f && !fixedSwing)
            {
                float side = Vector3.Dot(from.Value - transform.position, transform.forward);
                swingSign = side > 0f ? 1f : -1f;
            }
            open = value;
            SFX.Play(open ? "door_open" : "door_close", SoundPos, 0.85f);
        }

        public void Unlock() { isLocked = false; }

        void Update()
        {
            if (isLocked && !string.IsNullOrEmpty(requiredFlag) && GameFlags.Has(requiredFlag)) isLocked = false;
            if (obstacle && obstacle.enabled != isLocked) obstacle.enabled = isLocked;
            float target = open ? 1f : 0f;
            if (!Mathf.Approximately(t, target))
            {
                t = Mathf.MoveTowards(t, target, Time.deltaTime * speed);
                Apply();
            }
        }

        void Apply()
        {
            transform.localRotation = Quaternion.Euler(0f, baseYaw + Mathf.SmoothStep(0f, 1f, t) * Mathf.Abs(openAngle) * swingSign, 0f);
        }
    }
}
