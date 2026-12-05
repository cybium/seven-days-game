using UnityEngine;
using UnityEngine.EventSystems;

namespace Ridehli
{
    /// <summary>
    /// First-person walker for the FlatSpike scene: left-half virtual stick, right-half drag look
    /// on phones; WASD + right-mouse look in the editor. Torch is a spot light toggled by button,
    /// T key or the UI.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FlatSpikePlayer : MonoBehaviour
    {
        public Transform cameraTransform;
        public Light torch;
        public FlatSpikePower power;
        public FlatSpikeTouchUI ui;

        public float walkSpeed = 1.95f;
        public float lookSensitivity = 0.095f;
        public float stickRadiusFraction = 0.14f;

        CharacterController controller;
        float yaw;
        float pitch;
        float verticalSpeed;
        int moveFinger = -1;
        int lookFinger = -1;
        Vector2 stickOrigin;
        Vector2 stickDelta;
        Vector2 lastLook;

        public bool TorchOn { get; private set; }

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            controller = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
            if (torch != null) torch.enabled = false;
        }

        void Start()
        {
            if (power == null) power = FindAnyObjectByType<FlatSpikePower>();
            if (ui == null) ui = FindAnyObjectByType<FlatSpikeTouchUI>();
            if (power != null) power.ui = ui;
            if (ui != null) ui.Bind(this, power);
        }

        void Update()
        {
            if (Application.isEditor || Application.platform == RuntimePlatform.WindowsPlayer)
                DesktopInput();

            TouchInput();

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Vector2 move = DesktopMoveAxis() + StickAxis();
            if (move.sqrMagnitude > 1f) move.Normalize();

            Vector3 planar = transform.right * move.x + transform.forward * move.y;
            if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -1f;
            else verticalSpeed += Physics.gravity.y * dt;

            controller.Move((planar * walkSpeed + Vector3.up * verticalSpeed) * dt);

            transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (cameraTransform != null)
                cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            if (power != null && Input.GetKeyDown(KeyCode.P)) power.Toggle();
        }

        public void ToggleTorch()
        {
            TorchOn = !TorchOn;
            if (torch != null) torch.enabled = TorchOn;
            if (ui != null) ui.RefreshTorch(TorchOn);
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
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.4f, -80f, 80f);
            }
            if (Input.GetKeyDown(KeyCode.T)) ToggleTorch();
        }

        Vector2 StickAxis()
        {
            if (moveFinger < 0) return Vector2.zero;
            float radius = Mathf.Max(60f, Screen.height * stickRadiusFraction);
            Vector2 clamped = Vector2.ClampMagnitude(stickDelta, radius);
            Vector2 axis = clamped / radius;
            return new Vector2(axis.x, axis.y);
        }

        void TouchInput()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        if (IsOverUi(touch.fingerId)) break;
                        if (touch.position.x < Screen.width * 0.5f)
                        {
                            if (moveFinger >= 0) break;
                            moveFinger = touch.fingerId;
                            stickOrigin = touch.position;
                            stickDelta = Vector2.zero;
                            if (ui != null) ui.ShowStick(touch.position);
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
                            if (ui != null) ui.ShowStick(stickOrigin);
                            if (ui != null) ui.UpdateStick(StickAxis());
                        }
                        else if (touch.fingerId == lookFinger)
                        {
                            Vector2 delta = touch.position - lastLook;
                            lastLook = touch.position;
                            yaw += delta.x * lookSensitivity;
                            pitch = Mathf.Clamp(pitch - delta.y * lookSensitivity, -80f, 80f);
                        }
                        break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        if (touch.fingerId == moveFinger)
                        {
                            moveFinger = -1;
                            stickDelta = Vector2.zero;
                            if (ui != null) ui.HideStick();
                        }
                        if (touch.fingerId == lookFinger) lookFinger = -1;
                        break;
                }
            }
        }

        static bool IsOverUi(int fingerId)
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(fingerId);
        }
    }
}
