using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HH
{
    /// <summary>First-person movement: WASD, Shift run (stamina), C/Ctrl crouch, mouse look.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Speeds (m/s)")]
        public float walkSpeed = 2.4f;
        public float runSpeed = 4.6f;
        public float crouchSpeed = 1.2f;
        public float gravity = -18f;

        [Header("Look")]
        public float mouseSensitivity = 0.12f;
        public float maxPitch = 85f;

        [Header("Crouch")]
        public float standHeight = 1.8f;
        public float crouchHeight = 1.1f;
        public float standEye = 1.62f;
        public float crouchEye = 0.95f;

        [Header("Stamina (seconds of running)")]
        public float maxStamina = 5f;
        public float staminaRegen = 1f;

        [Header("Head bob")]
        public float bobAmount = 0.035f;
        public float bobFrequency = 1.8f;

        public Transform cameraRoot;

        /// <summary>Blocks everything (menus, cutscenes).</summary>
        public bool InputLocked { get; set; }
        /// <summary>Blocks walking but still allows looking around (hiding, ladders).</summary>
        public bool MovementLocked { get; set; }
        public bool IsCrouching { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsHidden { get; set; }
        public float Stamina { get; private set; }
        public float Stamina01 => maxStamina > 0 ? Stamina / maxStamina : 1f;

        /// <summary>Fired on every footstep with the audio volume to play it at.</summary>
        public event Action<float> Footstep;

        CharacterController cc;
        float pitch, yVel, stepDist, bobT, eyeHeight;
        bool exhausted, crouchToggled;
        float airTime;
        float? eyeOverride;

        void Awake()
        {
            Instance = this;
            cc = GetComponent<CharacterController>();
            if (!cameraRoot)
            {
                var cam = GetComponentInChildren<Camera>();
                if (cam) cameraRoot = cam.transform;
            }
            Stamina = maxStamina;
            eyeHeight = standEye;
        }

        void Start()
        {
            HUD.Ensure();
            GameSettings.Load();
            LockCursor(!GameMenu.MainOpen);
        }

        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>Point the view (used by tests and cutscenes).</summary>
        public void SetLook(float yaw, float newPitch)
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            pitch = Mathf.Clamp(newPitch, -maxPitch, maxPitch);
        }

        /// <summary>Caught by an enemy: freeze everything, the DayManager moves the body and camera.</summary>
        public void BeginCaught()
        {
            cc.enabled = false;
            MovementLocked = true;
            IsHidden = false;
            eyeOverride = null;
            crouchToggled = false;
            IsCrouching = false;
        }

        /// <summary>Turns the view towards a world point (t = 0..1 blend).</summary>
        public void LookTowards(Vector3 point, float t)
        {
            var d = point - cameraRoot.position;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float p = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, yaw, 0f), t);
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(p, -maxPitch, maxPitch), t);
            cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>Wake up somewhere for a new day. Inventory is kept.</summary>
        public void Respawn(Vector3 position, float yaw)
        {
            eyeOverride = null;
            eyeHeight = standEye;
            IsHidden = false;
            Stamina = maxStamina;
            exhausted = false;
            cc.height = standHeight;
            cc.center = new Vector3(0f, standHeight * 0.5f, 0f);
            Teleport(position, yaw);
            MovementLocked = false;
        }

        /// <summary>Puts the camera at camPos (inside a wardrobe / under a bed) and freezes walking.</summary>
        public void EnterHide(Vector3 camPos, float yaw)
        {
            cc.enabled = false;
            IsHidden = true;
            MovementLocked = true;
            crouchToggled = false;
            IsCrouching = false;
            eyeOverride = 0.5f;
            transform.SetPositionAndRotation(camPos - Vector3.up * 0.5f, Quaternion.Euler(0f, yaw, 0f));
            pitch = 0f;
        }

        public void ExitHide(Vector3 position, float yaw)
        {
            eyeOverride = null;
            eyeHeight = standEye;
            IsHidden = false;
            Teleport(position, yaw);
            MovementLocked = false;
        }

        public void Teleport(Vector3 position, float yaw)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            pitch = 0f;
            yVel = 0f;
            airTime = 0f;
            cc.enabled = true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            // Esc opens the pause menu (GameMenu); a click puts the mouse back into the game if it got loose
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked && !GameMenu.AnyOpen) LockCursor(true);

            bool canLook = !InputLocked && kb != null;
            bool canAct = canLook && !MovementLocked;

            // Look
            if (canLook && mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 d = mouse.delta.ReadValue() * mouseSensitivity * GameSettings.Sensitivity;
                if (GameSettings.InvertY) d.y = -d.y;
                transform.Rotate(0f, d.x, 0f);
                pitch = Mathf.Clamp(pitch - d.y, -maxPitch, maxPitch);
            }

            // Move input
            Vector2 mv = Vector2.zero;
            if (canAct)
            {
                if (kb.wKey.isPressed) mv.y += 1f;
                if (kb.sKey.isPressed) mv.y -= 1f;
                if (kb.dKey.isPressed) mv.x += 1f;
                if (kb.aKey.isPressed) mv.x -= 1f;
            }
            mv = Vector2.ClampMagnitude(mv, 1f);

            // Crouch: tap C (or Ctrl) to crouch, tap again to stand. Starting to run also stands you up.
            if (canAct && (kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame)) crouchToggled = !crouchToggled;
            bool runKey = canAct && kb.leftShiftKey.isPressed && mv.y > 0.1f;
            if (runKey && kb.leftShiftKey.wasPressedThisFrame && crouchToggled) crouchToggled = false;
            if (crouchToggled) IsCrouching = true;
            else if (IsCrouching && CanStand()) IsCrouching = false;

            // Run + stamina
            bool wantRun = runKey && !IsCrouching;
            if (exhausted && Stamina > maxStamina * 0.35f) exhausted = false;
            IsRunning = wantRun && !exhausted && Stamina > 0f;
            if (IsRunning)
            {
                Stamina -= dt;
                if (Stamina <= 0f) { Stamina = 0f; exhausted = true; }
            }
            else Stamina = Mathf.Min(maxStamina, Stamina + staminaRegen * dt);

            float speed = IsRunning ? runSpeed : IsCrouching ? crouchSpeed : walkSpeed;
            Vector3 move = (transform.right * mv.x + transform.forward * mv.y) * speed;

            if (cc.enabled)
            {
                // Landing after a drop (e.g. through a broken floor): a heavy thud the crawler can hear.
                if (cc.isGrounded)
                {
                    if (airTime > 0.35f)
                    {
                        SFX.Play("item_drop", transform.position, 1f, 0.05f, 15f);
                        SFX.Play("footstep_wood", transform.position, 1f, 0.05f, 15f);
                        NoiseSystem.Emit(transform.position, 8f, "landing", Hearer.Crawler);
                    }
                    airTime = 0f;
                }
                else airTime += dt;

                if (cc.isGrounded && yVel < 0f) yVel = -2f;
                yVel += gravity * dt;
                move.y = yVel;
                cc.Move(move * dt);

                // Capsule height
                float targetH = IsCrouching ? crouchHeight : standHeight;
                cc.height = Mathf.MoveTowards(cc.height, targetH, dt * 4f);
                cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
            }
            float targetEye = eyeOverride ?? (IsCrouching ? crouchEye : standEye);
            eyeHeight = eyeOverride.HasValue ? targetEye : Mathf.MoveTowards(eyeHeight, targetEye, dt * 4f);

            // Footsteps + head bob
            float hs = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
            float bob = 0f;
            if (cc.enabled && cc.isGrounded && hs > 0.3f)
            {
                stepDist += hs * dt;
                float stride = IsRunning ? 1.5f : IsCrouching ? 0.8f : 1.0f;
                if (stepDist >= stride)
                {
                    stepDist = 0f;
                    // Footsteps never alert the chaser. Only the blind crawler hears them (not while crouching).
                    if (!IsCrouching)
                        NoiseSystem.Emit(transform.position, IsRunning ? 10f : 3f, IsRunning ? "run" : "walk", Hearer.Crawler);
                    Footstep?.Invoke(IsRunning ? 0.75f : IsCrouching ? 0.2f : 0.45f);
                }
                bobT += dt * bobFrequency * (hs / walkSpeed) * Mathf.PI * 2f;
                bob = Mathf.Sin(bobT) * bobAmount * (IsCrouching ? 0.5f : 1f);
            }

            if (cameraRoot)
            {
                cameraRoot.localPosition = new Vector3(0f, eyeHeight + bob, 0f);
                cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }

        bool CanStand()
        {
            float r = cc.radius * 0.9f;
            Vector3 start = transform.position + Vector3.up * (crouchHeight - r);
            return !Physics.SphereCast(start, r, Vector3.up, out _, standHeight - crouchHeight + 0.05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
    }
}
