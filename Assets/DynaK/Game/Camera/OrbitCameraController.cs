using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// Perspective orbit camera around a ground-plane focus. RMB / Alt+LMB orbit, MMB pan, scroll zoom.
    /// Keys: 1 = top-down, 2 = default oblique, 3 = follow missile (when a follow target is set).
    /// Camera state never enters Plan / undo. Left-click is left for UI / picking.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class OrbitCameraController : MonoBehaviour
    {
        public Transform FollowTarget;
        public float Distance = 42f;
        public float MinDistance = 8f;
        public float MaxDistance = 120f;
        public float Pitch = 55f;
        public float MinPitch = 18f;
        public float MaxPitch = 89f;
        public float Yaw = 40f;
        public float Fov = 45f;
        public float OrbitSensitivity = 0.18f;
        public float PanSensitivity = 0.02f;
        public float ZoomSensitivity = 2.5f;
        public Vector3 Focus;
        public float FocusY = 0f;

        public double BoundMinX = -30;
        public double BoundMinY = -30;
        public double BoundMaxX = 30;
        public double BoundMaxY = 30;

        public bool FollowEnabled;

        private Camera _cam;
        private bool _orbiting;
        private bool _panning;
        private float _lastGroundClickTime = -1f;
        private float _lastPinchDistance = -1f;
        private Vector2 _lastTwoFingerCenter;

        public Camera Cam
        {
            get
            {
                if (_cam == null) _cam = GetComponent<Camera>();
                return _cam;
            }
        }

        public void ApplyLevelFraming(LevelSpec spec)
        {
            if (spec == null) return;
            BoundMinX = spec.PreviewCamMinX;
            BoundMinY = spec.PreviewCamMinY;
            BoundMaxX = spec.PreviewCamMaxX;
            BoundMaxY = spec.PreviewCamMaxY;
            Distance = Mathf.Clamp((float)spec.PreviewCamDistance, MinDistance, MaxDistance);
            Pitch = Mathf.Clamp((float)spec.PreviewCamPitchDeg, MinPitch, MaxPitch);
            Yaw = (float)spec.PreviewCamYawDeg;
            Focus = SimToWorld.Pos(
                0.5 * (spec.PreviewCamMinX + spec.PreviewCamMaxX),
                0.5 * (spec.PreviewCamMinY + spec.PreviewCamMaxY),
                FocusY);
            ApplyDefaultOblique();
        }

        public void ApplyTopDown()
        {
            Pitch = MaxPitch;
            FollowEnabled = false;
            ApplyTransform();
        }

        public void ApplyDefaultOblique()
        {
            Pitch = Mathf.Clamp(Pitch <= MinPitch + 1f ? 55f : Pitch, MinPitch, MaxPitch);
            FollowEnabled = false;
            ApplyTransform();
        }

        public void SetFollow(Transform target, bool enabled)
        {
            FollowTarget = target;
            FollowEnabled = enabled && target != null;
        }

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.orthographic = false;
            _cam.fieldOfView = Fov;
            ApplyTransform();
        }

        private void LateUpdate()
        {
            HandleInput();
            if (FollowEnabled && FollowTarget != null)
            {
                Vector3 p = FollowTarget.position;
                Focus = new Vector3(p.x, FocusY, p.z);
                ClampFocus();
            }

            ApplyTransform();
        }

        private void HandleInput()
        {
            if (HandleTouch()) return;

            // Orbit: right mouse, or Alt + left mouse (does not steal plain LMB from the timeline).
            bool wantOrbit = Input.GetMouseButton(1) || (Input.GetMouseButton(0) && (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)));
            bool wantPan = Input.GetMouseButton(2);

            if (wantOrbit && !_panning)
            {
                if (!_orbiting) _orbiting = true;
                Yaw += Input.GetAxis("Mouse X") * OrbitSensitivity * 10f;
                Pitch -= Input.GetAxis("Mouse Y") * OrbitSensitivity * 10f;
                Pitch = Mathf.Clamp(Pitch, MinPitch, MaxPitch);
            }
            else
            {
                _orbiting = false;
            }

            if (wantPan && !_orbiting)
            {
                _panning = true;
                Vector3 right = transform.right;
                Vector3 flatFwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                if (flatFwd.sqrMagnitude < 1e-4f) flatFwd = Vector3.forward;
                float scale = Distance * PanSensitivity;
                Focus -= right * (Input.GetAxis("Mouse X") * scale);
                Focus -= flatFwd * (Input.GetAxis("Mouse Y") * scale);
                ClampFocus();
            }
            else
            {
                _panning = false;
            }

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                Distance = Mathf.Clamp(Distance - scroll * ZoomSensitivity, MinDistance, MaxDistance);
            }

            if (Input.GetKeyDown(KeyCode.Alpha1)) ApplyTopDown();
            if (Input.GetKeyDown(KeyCode.Alpha2)) ApplyDefaultOblique();
            if (Input.GetKeyDown(KeyCode.Alpha3) && FollowTarget != null) FollowEnabled = !FollowEnabled;

            // Double-click empty ground (above the timeline, no Alt) recentres focus via GroundPicker.
            if (Input.GetMouseButtonDown(0)
                && !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt)
                && Input.mousePosition.y > 180f)
            {
                float now = Time.unscaledTime;
                if (now - _lastGroundClickTime < 0.35f)
                {
                    Fx2 sim;
                    if (GroundPicker.TryPick(Cam, Input.mousePosition, out sim, FocusY))
                    {
                        Focus = SimToWorld.Pos(sim, FocusY);
                        ClampFocus();
                    }

                    _lastGroundClickTime = -1f;
                }
                else
                {
                    _lastGroundClickTime = now;
                }
            }
        }

        /// <summary>
        /// Touch: one finger above the timeline orbits; two fingers pinch-zoom and pan.
        /// Returns true when touch consumed the frame (skip mouse path).
        /// </summary>
        private bool HandleTouch()
        {
            if (Input.touchCount <= 0) return false;

            // Ignore touches that start on the bottom timeline band.
            const float timelineBand = 180f;
            if (Input.touchCount == 1)
            {
                Touch t = Input.GetTouch(0);
                if (t.position.y < timelineBand)
                {
                    _orbiting = false;
                    _lastPinchDistance = -1f;
                    return false;
                }

                if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    _orbiting = true;
                    _panning = false;
                    Yaw += t.deltaPosition.x * OrbitSensitivity * 0.25f;
                    Pitch -= t.deltaPosition.y * OrbitSensitivity * 0.25f;
                    Pitch = Mathf.Clamp(Pitch, MinPitch, MaxPitch);
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    _orbiting = false;
                }

                _lastPinchDistance = -1f;
                return true;
            }

            if (Input.touchCount >= 2)
            {
                Touch a = Input.GetTouch(0);
                Touch b = Input.GetTouch(1);
                Vector2 center = (a.position + b.position) * 0.5f;
                float dist = Vector2.Distance(a.position, b.position);

                if (_lastPinchDistance > 0f)
                {
                    float delta = dist - _lastPinchDistance;
                    Distance = Mathf.Clamp(Distance - delta * ZoomSensitivity * 0.05f, MinDistance, MaxDistance);

                    Vector2 centerDelta = center - _lastTwoFingerCenter;
                    Vector3 right = transform.right;
                    Vector3 flatFwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                    if (flatFwd.sqrMagnitude < 1e-4f) flatFwd = Vector3.forward;
                    float scale = Distance * PanSensitivity * 0.15f;
                    Focus -= right * (centerDelta.x * scale);
                    Focus -= flatFwd * (centerDelta.y * scale);
                    ClampFocus();
                    _panning = true;
                    _orbiting = false;
                }

                _lastPinchDistance = dist;
                _lastTwoFingerCenter = center;
                return true;
            }

            _lastPinchDistance = -1f;
            return false;
        }

        private void ClampFocus()
        {
            float minX = (float)BoundMinX, maxX = (float)BoundMaxX;
            float minZ = (float)BoundMinY, maxZ = (float)BoundMaxY;
            Focus.x = Mathf.Clamp(Focus.x, minX, maxX);
            Focus.z = Mathf.Clamp(Focus.z, minZ, maxZ);
            Focus.y = FocusY;
        }

        public void ApplyTransform()
        {
            ClampFocus();
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -Distance);
            transform.position = Focus + offset;
            transform.rotation = rot;
            if (Cam != null) Cam.fieldOfView = Fov;
        }

        /// <summary>True while the camera is consuming mouse drag — UI should ignore the same drag.</summary>
        public bool IsConsumingPointer
        {
            get { return _orbiting || _panning; }
        }
    }
}
