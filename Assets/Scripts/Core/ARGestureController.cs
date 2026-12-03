using System;
using UnityEngine;

namespace ARGlobe
{
    /// <summary>
    /// Globe touch / mouse interaction on the globe GameObject.
    /// Old Input Manager API only (UnityEngine.Input). Distinguishes tap vs drag;
    /// touches that begin over UI are ignored for their whole lifetime.
    ///
    /// Xoay theo CAMERA (khong theo truc the gioi Vector3.up/right):
    ///  - Turntable (mac dinh): keo ngang = quay quanh truc Bac-Nam cua qua cau;
    ///    keo doc = nghieng quanh truc ngang cua man hinh (camera.right), gioi han maxTiltDeg.
    ///    Khong bao gio sinh xoay quanh truc vuong goc man hinh -> cuc Bac khong bi lech nghieng.
    ///  - Trackball: keo ngang quanh camera.up, keo doc quanh camera.right (tu do hon, co the lech dan).
    /// </summary>
    public class ARGestureController : MonoBehaviour
    {
        public enum RotationMode { Turntable, Trackball }

        [Header("Tốc độ tương tác")]
        [Tooltip("Do quay cho moi pixel keo.")]
        public float rotationSpeed = 0.5f;
        public float zoomSpeed = 0.005f;
        [Tooltip("Code default; the Globe Inspector may override.")]
        public float minScale = 0.5f;
        [Tooltip("Code default; the Globe Inspector may override.")]
        public float maxScale = 2f;

        [Header("Kiểu xoay")]
        public RotationMode rotationMode = RotationMode.Turntable;
        [Tooltip("Turntable: goc nghieng toi da cua truc Bac-Nam so voi chieu dung man hinh (do). 90 = xem thang cuc.")]
        [Range(10f, 90f)] public float maxTiltDeg = 90f;
        [Tooltip("Camera dung lam he quy chieu xoay. Trong = Camera.main (ARCamera).")]
        public Camera viewCamera;

        [Header("Tap vs drag")]
        [Tooltip("Nguong di chuyen de tinh la KEO, theo milimet tren man hinh (doc lap mat do diem anh).")]
        public float tapSlopMm = 3f;
        [Tooltip("Nguong du phong (pixel) khi thiet bi khong bao Screen.dpi.")]
        public float tapMaxMovePx = 20f;
        [Tooltip("Toa do duoc tinh la cham neu giu ngan hon giay nay.")]
        public float tapMaxDuration = 0.35f;

        [Header("Drag")]
        [Tooltip("Khi true, keo chi bat dau neu dau chuot trung Globe. Khi false keo bat dau o ngoai UI.")]
        public bool requireStartOnGlobe = false;

        /// <summary>Duoc Task D ket noi.</summary>
        public event Action<Vector2> Tapped;
        /// <summary>Dang trong chuyen dong xoay hoac phong to.</summary>
        public bool IsInteracting { get; private set; }

        //----- state mot ngon ------------------------------------------------
        int _fingerId = -1;
        Vector2 _startPos;
        Vector2 _lastPos;
        float _startTime = -1f;
        bool _movedEnough;    // da vuot qua nguong keo
        bool _blockedUI;      // bat dau tren UI -> bo qua toan bo dau chuot nay

        //----- vuot 2 ngon ---------------------------------------------------
        float _prevPinchDist;
        bool _pinching;

        /// <summary>Nguong keo hien tai (pixel).</summary>
        public float TapSlopPx
        {
            get
            {
                float dpi = Screen.dpi;
                if (dpi > 1f && tapSlopMm > 0f) return Mathf.Max(8f, dpi / 25.4f * tapSlopMm);
                return tapMaxMovePx;
            }
        }

        void Update()
        {
            if (Input.touchCount > 0)
            {
                UpdateTouch();
                return;
            }

#if UNITY_EDITOR
            UpdateMouse();
#endif
        }

        //====================================================================
        // mobile touch
        //====================================================================
        void UpdateTouch()
        {
            if (Input.touchCount == 1)
            {
                var t = Input.GetTouch(0);

                if (t.phase == TouchPhase.Began)
                {
                    EndPinch();
                    _blockedUI = IsPointerOverUI(t.fingerId);
                    if (_blockedUI || (requireStartOnGlobe && !IsPointerOverGlobe(t.position)))
                    {
                        _fingerId = -1;
                        IsInteracting = false;
                        return;
                    }

                    _fingerId = t.fingerId;
                    _startPos = t.position;
                    _lastPos = t.position;
                    _startTime = Time.unscaledTime;
                    _movedEnough = false;
                    IsInteracting = false;
                }
                else if (_fingerId == t.fingerId)
                {
                    if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                    {
                        Vector2 delta = t.position - _lastPos;
                        _lastPos = t.position;

                        if (!_movedEnough && (t.position - _startPos).magnitude >= TapSlopPx)
                            _movedEnough = true;

                        if (_movedEnough && delta.sqrMagnitude > 0f)
                        {
                            IsInteracting = true;
                            ApplyRotation(delta.x * rotationSpeed, delta.y * rotationSpeed);
                        }
                    }
                    else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        if (t.phase == TouchPhase.Ended) TryFireTap(t.position);
                        _fingerId = -1;
                        IsInteracting = false;
                    }
                }
            }
            else if (Input.touchCount == 2)
            {
                // chuyen dong 2 ngon khong bao gio la cham
                _fingerId = -1;
                IsInteracting = false;

                var t0 = Input.GetTouch(0);
                var t1 = Input.GetTouch(1);
                bool began = t0.phase == TouchPhase.Began || t1.phase == TouchPhase.Began;
                bool moved = t0.phase == TouchPhase.Moved || t1.phase == TouchPhase.Moved;
                bool ended = t0.phase == TouchPhase.Ended || t0.phase == TouchPhase.Canceled ||
                             t1.phase == TouchPhase.Ended || t1.phase == TouchPhase.Canceled;

                if (began)
                {
                    // pinch bat dau tren UI thi bo qua
                    bool overUI = IsPointerOverUI(t0.fingerId) || IsPointerOverUI(t1.fingerId);
                    _prevPinchDist = (t0.position - t1.position).magnitude;
                    _pinching = !overUI;
                }
                else if (_pinching && moved)
                {
                    float dist = (t0.position - t1.position).magnitude;
                    float diff = dist - _prevPinchDist;
                    _prevPinchDist = dist;
                    ApplyZoom(diff * zoomSpeed);
                    IsInteracting = true;
                }

                if (ended) EndPinch();
            }
            else
            {
                EndPinch();
                _fingerId = -1;
                IsInteracting = false;
            }
        }

        void TryFireTap(Vector2 pos)
        {
            float duration = Time.unscaledTime - _startTime;
            if (!_movedEnough && duration < tapMaxDuration && Tapped != null)
                Tapped(pos);
        }

        //====================================================================
        // editor mouse
        //====================================================================
#if UNITY_EDITOR
        void UpdateMouse()
        {
            Vector2 pos = Input.mousePosition;

            if (Input.GetMouseButtonDown(0))
            {
                EndPinch();
                _blockedUI = IsPointerOverUI(-1);
                if (_blockedUI || (requireStartOnGlobe && !IsPointerOverGlobe(pos)))
                {
                    _startTime = -1f;
                }
                else
                {
                    _startPos = pos;
                    _lastPos = pos;
                    _startTime = Time.unscaledTime;
                    _movedEnough = false;
                    IsInteracting = false;
                }
            }

            if (Input.GetMouseButton(0) && _startTime >= 0f)
            {
                Vector2 delta = pos - _lastPos;
                _lastPos = pos;
                if (!_movedEnough && (pos - _startPos).magnitude >= TapSlopPx)
                    _movedEnough = true;
                if (_movedEnough && delta.sqrMagnitude > 0f)
                {
                    IsInteracting = true;
                    ApplyRotation(delta.x * rotationSpeed, delta.y * rotationSpeed);
                }
            }

            if (Input.GetMouseButtonUp(0) && _startTime >= 0f)
            {
                TryFireTap(pos);
                _startTime = -1f;
                IsInteracting = false;
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll != 0f && !IsPointerOverUI(-1))
                ApplyZoom(scroll * 0.1f);
        }
#endif

        //====================================================================
        // xoay / zoom
        //====================================================================
        /// <param name="yawDeg">keo ngang (duong = keo sang phai)</param>
        /// <param name="pitchDeg">keo doc (duong = keo len)</param>
        void ApplyRotation(float yawDeg, float pitchDeg)
        {
            var cam = viewCamera != null ? viewCamera : Camera.main;
            if (cam == null) return;
            Vector3 camUp = cam.transform.up;
            Vector3 camRight = cam.transform.right;

            if (rotationMode == RotationMode.Trackball)
            {
                transform.Rotate(camUp, -yawDeg, Space.World);
                transform.Rotate(camRight, pitchDeg, Space.World);
                return;
            }

            // --- Turntable ---
            // 1) keo ngang: quay quanh truc Bac-Nam cua chinh qua cau (local up cua Unity Sphere = cuc Bac)
            Vector3 pole = transform.up;
            float sign = Vector3.Dot(pole, camUp) >= 0f ? 1f : -1f;
            transform.Rotate(pole, -yawDeg * sign, Space.World);

            // 2) keo doc: nghieng quanh truc ngang man hinh, gioi han goc nghieng
            Vector3 poleOnPlane = Vector3.ProjectOnPlane(transform.up, camRight);
            if (poleOnPlane.sqrMagnitude > 1e-6f)
            {
                float tilt = Vector3.SignedAngle(camUp, poleOnPlane, camRight);
                float target = Mathf.Clamp(tilt + pitchDeg, -maxTiltDeg, maxTiltDeg);
                pitchDeg = target - tilt;
            }
            if (Mathf.Abs(pitchDeg) > 1e-4f)
                transform.Rotate(camRight, pitchDeg, Space.World);
        }

        void ApplyZoom(float amount)
        {
            float s = Mathf.Clamp(transform.localScale.x + amount, minScale, maxScale);
            transform.localScale = new Vector3(s, s, s);
            IsInteracting = true;
        }

        //====================================================================
        // helpers
        //====================================================================
        bool IsPointerOverUI(int fingerId)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return false;
            return fingerId >= 0 ? es.IsPointerOverGameObject(fingerId) : es.IsPointerOverGameObject();
        }

        bool IsPointerOverGlobe(Vector2 screenPos)
        {
            var cam = viewCamera != null ? viewCamera : Camera.main;
            if (cam == null) return false;
            Ray ray = cam.ScreenPointToRay(screenPos);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
                return hit.transform == transform || hit.transform.IsChildOf(transform);
            return false;
        }

        void EndPinch() { _pinching = false; }
    }
}
