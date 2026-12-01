using System;
using UnityEngine;

namespace ARGlobe
{
    /// <summary>
    /// Globe touch / mouse interaction on the globe GameObject.
    /// Old Input Manager API only (UnityEngine.Input). Distinguishes tap vs drag;
    /// touches that begin over UI are ignored for their whole lifetime.
    /// </summary>
    public class ARGestureController : MonoBehaviour
    {
        [Header("Tốc độ tương tác")]
        public float rotationSpeed = 0.5f;
        public float zoomSpeed = 0.005f;
        [Tooltip("Code default; the Globe Inspector may override.")]
        public float minScale = 0.5f;
        [Tooltip("Code default; the Globe Inspector may override.")]
        public float maxScale = 2f;

        [Header("Tap vs drag")]
        [Tooltip("Toa do duoc tinh la cham neu di chuyen it hon ngưỡng nay (pixel).")]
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
        float _startTime;
        bool _movedEnough;    // da vuot qua tapMaxMovePx
        bool _everMoved;      // da di chuyen gi duoc (de phan biet cham vs keo)
        bool _blockedUI;      // bat dau tren UI -> bo qua toan bo dau chuot nay

        //----- vuot 2 ngon ---------------------------------------------------
        float _prevPinchDist;
        bool _pinching;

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
                    if (_blockedUI)
                    {
                        _fingerId = -1;
                        IsInteracting = false;
                        return;
                    }
                    if (requireStartOnGlobe && !IsPointerOverGlobe(t.position))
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
                    _everMoved = false;
                    IsInteracting = false;
                }
                else if (_fingerId == t.fingerId)
                {
                    if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                    {
                        var delta = t.position - _lastPos;
                        _lastPos = t.position;
                        _everMoved = true;

                        if (!IsPointerOverUI(t.fingerId) && !_blockedUI)
                        {
                            if (!_movedEnough && (t.position - _startPos).magnitude >= tapMaxMovePx)
                                _movedEnough = true;

                            if (_movedEnough)
                            {
                                IsInteracting = true;
                                float rotX = delta.x * rotationSpeed;
                                float rotY = delta.y * rotationSpeed;
                                transform.Rotate(Vector3.up, -rotX, Space.World);
                                transform.Rotate(Vector3.right, rotY, Space.World);
                            }
                        }
                    }
                    else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        TryFireTap(t);
                        _fingerId = -1;
                        IsInteracting = false;
                    }
                }
            }
            else if (Input.touchCount == 2)
            {
                // mot chuyen dong co 2 ngon bao gio khong duoc xem la cham
                EndTapCandidate();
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
                    _prevPinchDist = (t0.position - t1.position).magnitude;
                    _pinching = true;
                }
                else if (_pinching && moved)
                {
                    float dist = (t0.position - t1.position).magnitude;
                    float diff = dist - _prevPinchDist;
                    _prevPinchDist = dist;
                    Vector3 scale = transform.localScale + Vector3.one * diff * zoomSpeed;
                    float s = Mathf.Clamp(scale.x, minScale, maxScale);
                    transform.localScale = new Vector3(s, s, s);
                    IsInteracting = true;
                }

                if (ended) EndPinch();
            }
            else
            {
                EndTapCandidate();
                EndPinch();
                _fingerId = -1;
                IsInteracting = false;
            }
        }

        void TryFireTap(Touch t)
        {
            float duration = Time.unscaledTime - _startTime;
            bool isTap = !_movedEnough &&
                         duration < tapMaxDuration &&
                         !(_everMoved && _movedEnough);
            if (isTap && Tapped != null)
                Tapped(t.position);
        }

        void EndTapCandidate() { _fingerId = -1; }

        //====================================================================
        // editor mouse
        //====================================================================
#if UNITY_EDITOR
        void UpdateMouse()
        {
            bool down = Input.GetMouseButtonDown(0);
            bool hold = Input.GetMouseButton(0);
            bool up = Input.GetMouseButtonUp(0);
            Vector2 pos = Input.mousePosition;

            if (down)
            {
                EndPinch();
                _blockedUI = IsPointerOverUI(-1);
                if (_blockedUI) return;
                if (requireStartOnGlobe && !IsPointerOverGlobe(pos)) return;

                _startPos = pos;
                _lastPos = pos;
                _startTime = Time.unscaledTime;
                _movedEnough = false;
                _everMoved = false;
                IsInteracting = false;
            }

            if (hold && _startTime >= 0f && !_blockedUI)
            {
                float rotX = Input.GetAxis("Mouse X") * rotationSpeed * 5f;
                float rotY = Input.GetAxis("Mouse Y") * rotationSpeed * 5f;
                if (Mathf.Abs(rotX) > 0.0001f || Mathf.Abs(rotY) > 0.0001f)
                {
                    if (!_movedEnough && (pos - _startPos).magnitude >= tapMaxMovePx)
                        _movedEnough = true;
                    _everMoved = true;
                    if (_movedEnough)
                    {
                        IsInteracting = true;
                        transform.Rotate(Vector3.up, -rotX, Space.World);
                        transform.Rotate(Vector3.right, rotY, Space.World);
                    }
                }
            }

            if (up && _startTime >= 0f && !_blockedUI)
            {
                float duration = Time.unscaledTime - _startTime;
                bool isTap = !_movedEnough && duration < tapMaxDuration && !(_everMoved && _movedEnough);
                if (isTap && Tapped != null)
                    Tapped(pos);
                _startTime = -1f;
                IsInteracting = false;
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll != 0f)
            {
                Vector3 scale = transform.localScale + Vector3.one * scroll * 0.1f;
                float s = Mathf.Clamp(scale.x, minScale, maxScale);
                transform.localScale = new Vector3(s, s, s);
                IsInteracting = true;
            }
        }
#endif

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
            var cam = Camera.main;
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
