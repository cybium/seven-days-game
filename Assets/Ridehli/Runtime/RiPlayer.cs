using Ridehli.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ridehli
{
    /// <summary>
    /// First-person body: left-half virtual stick, right-half drag look, WASD + right mouse in the
    /// editor. Sneak is a toggle, sprint is the stick pushed fully. Reports footsteps to the game,
    /// supports hiding inside props and being frozen by menus/answers.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class RiPlayer : MonoBehaviour
    {
        public Transform head;
        public Light torch;
        public RiGame game;

        public float walkSpeed = 1.7f;
        public float sprintSpeed = 3.0f;
        public float sneakSpeed = 0.8f;
        public float lookSensitivity = 0.09f;
        public float stickRadiusFraction = 0.14f;

        CharacterController controller;
        float yaw;
        float pitch;
        float vertical;
        int moveFinger = -1;
        int lookFinger = -1;
        Vector2 stickOrigin;
        Vector2 stickDelta;
        Vector2 lastLook;
        float stride;

        bool frozen;
        bool hiddenIn;
        float hiddenYaw;
        float hiddenPitch;
        Vector3 hideReturn;
        Vector3 hideAnchor;
        float hideYawLimit = 42f;
        float hidePitchLimit = 22f;

        public bool TorchOn { get; private set; }
        public bool SneakOn { get; private set; }
        public bool IsHidden { get { return hiddenIn; } }
        public Vector3 Eye { get { return head != null ? head.position : transform.position + Vector3.up * 1.6f; } }
        public Vector3 Forward { get { return head != null ? head.forward : transform.forward; } }

        float torchIntensity = 9f;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
            if (torch != null)
            {
                if (torch.intensity > 0f) torchIntensity = torch.intensity;
                torch.enabled = false;
                torch.intensity = 0f;
            }
        }

        public void SetFrozen(bool value)
        {
            frozen = value;
            if (value) stickDelta = Vector2.zero;
        }

        public void Teleport(Vector3 position, float yawDegrees)
        {
            Vector3 flat = new Vector3(position.x, position.y, position.z);
            if (controller.enabled) controller.enabled = false;
            transform.position = flat;
            yaw = yawDegrees;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            pitch = 0f;
            if (head != null) head.localRotation = Quaternion.identity;
            if (controller.enabled == false) controller.enabled = true;
            vertical = 0f;
        }

        void Update()
        {
            if (frozen) return;

            if (Application.isEditor || Application.platform == RuntimePlatform.WindowsPlayer) DesktopInput();
            TouchInput();

            Vector2 move = DesktopMoveAxis() + StickAxis();
            if (move.sqrMagnitude > 1f) move.Normalize();
            if (hiddenIn) move = Vector2.zero;

            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (head != null) head.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            if (game != null)
            {
                if (Input.GetKeyDown(KeyCode.E)) game.InteractPressed();
                if (Input.GetKeyDown(KeyCode.T)) ToggleTorch();
                if (Input.GetKeyDown(KeyCode.C)) ToggleSneak();
                if (Input.GetKeyDown(KeyCode.Q)) game.LeaveHide();
                // Input becomes an intent; RiAuthority moves the body at its fixed step. Even in
                // solo the body is host-driven, which is the seam Netcode will use for clients.
                game.SubmitPlayerIntent(new PlayerIntent(move.x, move.y, SneakOn, TorchOn, false, null));
            }
        }

        /// <summary>
        /// Host-applied movement for one fixed step. Called by RiAuthority through RiGame, never
        /// from input code, so a networked client can predict with the same function.
        /// </summary>
        public void ApplyMove(Vector2 move, float dt)
        {
            if (dt <= 0f) return;
            if (hiddenIn)
            {
                transform.position = hideAnchor - new Vector3(0f, 1.62f, 0f) + Vector3.up * 0.02f;
                return;
            }
            if (move.sqrMagnitude > 1f) move.Normalize();

            bool sprinting = !SneakOn && move.magnitude > 0.88f;
            float speed = SneakOn ? sneakSpeed : (sprinting ? sprintSpeed : walkSpeed);
            Vector3 planar = transform.right * move.x + transform.forward * move.y;
            if (controller.isGrounded && vertical < 0f) vertical = -1f;
            else vertical += Physics.gravity.y * dt;
            controller.Move((planar * speed + Vector3.up * vertical) * dt);

            float travelled = planar.magnitude * speed * dt;
            if (travelled > 0.001f)
            {
                stride += travelled;
                if (stride >= 0.62f)
                {
                    stride = 0f;
                    float loudness = SneakOn ? 0.2f : (sprinting ? 0.9f : 0.5f);
                    if (game != null) game.PlayerStepped(loudness, sprinting);
                }
            }
        }

        Vector2 DesktopMoveAxis()
        {
            if (!Application.isEditor && Application.platform != RuntimePlatform.WindowsPlayer) return Vector2.zero;
            float x = 0f, y = 0f;
            if (Input.GetKey(KeyCode.A)) x -= 1f;
            if (Input.GetKey(KeyCode.D)) x += 1f;
            if (Input.GetKey(KeyCode.S)) y -= 1f;
            if (Input.GetKey(KeyCode.W)) y += 1f;
            return new Vector2(x, y);
        }

        void DesktopInput()
        {
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * 2.4f;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.4f, -78f, 78f);
                ClampWhileHidden();
            }
        }

        void ClampWhileHidden()
        {
            if (!hiddenIn) return;
            yaw = hiddenYaw + Mathf.Clamp(Mathf.DeltaAngle(hiddenYaw, yaw), -hideYawLimit, hideYawLimit);
            pitch = Mathf.Clamp(pitch, hiddenPitch - hidePitchLimit, hiddenPitch + hidePitchLimit);
        }

        Vector2 StickAxis()
        {
            if (moveFinger < 0) return Vector2.zero;
            float radius = Mathf.Max(60f, Screen.height * stickRadiusFraction);
            Vector2 clamped = Vector2.ClampMagnitude(stickDelta, radius);
            return clamped / radius;
        }

        void TouchInput()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId)) break;
                        if (touch.position.x < Screen.width * 0.5f)
                        {
                            if (moveFinger >= 0) break;
                            moveFinger = touch.fingerId;
                            stickOrigin = touch.position;
                            stickDelta = Vector2.zero;
                            if (game != null) game.Hud.ShowStick(touch.position);
                        }
                        else
                        {
                            if (lookFinger >= 0) break;
                            lookFinger = touch.fingerId;
                            lastLook = touch.position;
                        }
                        break;
                    case TouchPhase.Moved:
                    case TouchPhase.Stationary:
                        if (touch.fingerId == moveFinger)
                        {
                            stickDelta = touch.position - stickOrigin;
                            if (game != null)
                            {
                                game.Hud.ShowStick(stickOrigin);
                                game.Hud.UpdateStick(StickAxis());
                            }
                        }
                        else if (touch.fingerId == lookFinger)
                        {
                            Vector2 delta = touch.position - lastLook;
                            lastLook = touch.position;
                            yaw += delta.x * lookSensitivity;
                            pitch = Mathf.Clamp(pitch - delta.y * lookSensitivity, -78f, 78f);
                            ClampWhileHidden();
                        }
                        break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        if (touch.fingerId == moveFinger)
                        {
                            moveFinger = -1;
                            stickDelta = Vector2.zero;
                            if (game != null) game.Hud.HideStick();
                        }
                        if (touch.fingerId == lookFinger) lookFinger = -1;
                        break;
                }
            }
        }

        public void ToggleTorch()
        {
            if (hiddenIn) return;
            SetTorch(!TorchOn);
        }

        /// <summary>Single place that switches the beam and the HUD, so they can never disagree.</summary>
        public void SetTorch(bool on)
        {
            if (on && hiddenIn) on = false;
            bool changed = TorchOn != on;
            TorchOn = on;
            if (torch != null)
            {
                torch.enabled = TorchOn;
                torch.intensity = TorchOn ? torchIntensity : 0f;
            }
            if (changed) RiAudio.PlayAt(RiAudio.TorchClick, Eye, 0.5f, 3f, UnityEngine.Random.Range(0.96f, 1.05f));
            if (game != null) game.Hud.RefreshTorch(TorchOn);
        }

        public void ForceTorchOff()
        {
            SetTorch(false);
        }

        public void ToggleSneak()
        {
            SetSneak(!SneakOn);
        }

        /// <summary>Idempotent state setter the host uses; the toggle path goes through here too.</summary>
        public void SetSneak(bool on)
        {
            if (SneakOn == on) return;
            SneakOn = on;
            if (game != null && game.Hud != null) game.Hud.RefreshSneak(SneakOn);
        }

        public void EnterHide(Vector3 anchor, float faceYaw)
        {
            if (hiddenIn) return;
            hiddenIn = true;
            hideReturn = transform.position;
            hideAnchor = anchor;
            hiddenYaw = faceYaw;
            hiddenPitch = 0f;
            yaw = faceYaw;
            pitch = 0f;
            ForceTorchOff();
            if (controller != null) controller.enabled = false;
            transform.position = anchor - new Vector3(0f, 1.62f, 0f) + Vector3.up * 0.02f;
            if (head != null) head.localRotation = Quaternion.identity;
        }

        public void ExitHide(Vector3 fallback)
        {
            if (!hiddenIn) return;
            hiddenIn = false;
            transform.position = fallback;
            if (controller != null) controller.enabled = true;
            vertical = 0f;
        }

        public Vector3 HideReturnPoint
        {
            get { return hideReturn; }
        }
    }
}
