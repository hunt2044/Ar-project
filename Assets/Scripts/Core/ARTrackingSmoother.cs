using UnityEngine;

namespace ARGlobe
{
    [DefaultExecutionOrder(10000)]
    public class ARTrackingSmoother : MonoBehaviour
    {
        [Header("Tracking target")]
        [Tooltip("Kéo ImageTarget vào đây.")]
        public Transform trackingTarget;

        [Header("Độ bám tracking")]
        [Tooltip("Thấp = mượt hơn nhưng trễ hơn. Thử 8–15.")]
        public float positionSharpness = 12f;

        [Tooltip("Thấp = mượt hơn nhưng trễ hơn. Thử 8–15.")]
        public float rotationSharpness = 12f;

        private Vector3 _offsetPosition;
        private Quaternion _offsetRotation;

        private Vector3 _smoothPosition;
        private Quaternion _smoothRotation;
        private bool _initialized;

        private void Awake()
        {
            if (trackingTarget == null)
                trackingTarget = transform.parent;

            if (trackingTarget == null ||
                trackingTarget == transform ||
                trackingTarget.IsChildOf(transform))
            {
                Debug.LogError(
                    "ARTrackingSmoother: gán ImageTarget làm trackingTarget.",
                    this
                );

                enabled = false;
                return;
            }

            // Lưu vị trí neo ban đầu trong hệ tọa độ ImageTarget.
            _offsetPosition =
                trackingTarget.InverseTransformPoint(transform.position);

            _offsetRotation =
                Quaternion.Inverse(trackingTarget.rotation)
                * transform.rotation;
        }

        private void OnEnable()
        {
            _initialized = false;
        }

        private void LateUpdate()
        {
            if (trackingTarget == null)
                return;

            Vector3 targetPosition =
                trackingTarget.TransformPoint(_offsetPosition);

            Quaternion targetRotation =
                trackingTarget.rotation * _offsetRotation;

            if (!_initialized)
            {
                _smoothPosition = targetPosition;
                _smoothRotation = targetRotation;
                _initialized = true;
            }

            float dt = Time.unscaledDeltaTime;

            // Lọc mũ, ít phụ thuộc tốc độ khung hình.
            float positionWeight =
                1f - Mathf.Exp(-Mathf.Max(0f, positionSharpness) * dt);

            float rotationWeight =
                1f - Mathf.Exp(-Mathf.Max(0f, rotationSharpness) * dt);

            _smoothPosition = Vector3.Lerp(
                _smoothPosition,
                targetPosition,
                positionWeight
            );

            _smoothRotation = Quaternion.Slerp(
                _smoothRotation,
                targetRotation,
                rotationWeight
            );

            transform.SetPositionAndRotation(
                _smoothPosition,
                _smoothRotation
            );
        }

        // Có thể gọi khi target được nhận lại để bỏ độ trễ bắt kịp.
        public void ResetSmoothing()
        {
            _initialized = false;
        }
    }
}
