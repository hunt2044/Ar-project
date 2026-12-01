using System.Collections;
using UnityEngine;

namespace ARGlobe
{
    public class GlobeController : MonoBehaviour
    {
        public Transform globeRoot;
        public GlobeView view;
        public Camera arCamera;

        Coroutine _running;

        public void FocusOn(
            float lat,
            float lon,
            float duration = 0.8f)
        {
            if (_running != null)
                StopCoroutine(_running);

            _running = StartCoroutine(
                Rotate(lat, lon, duration)
            );
        }

        // Dùng để test Bài 6 từ sự kiện On Target Found.
        public void FocusAsia()
        {
            FocusOn(33f, 90f, 0.4f);
        }

        IEnumerator Rotate(
            float lat,
            float lon,
            float duration)
        {
            Camera cam =
                arCamera != null ? arCamera : Camera.main;

            if (cam == null ||
                globeRoot == null ||
                view == null ||
                view.globe == null)
            {
                _running = null;
                yield break;
            }

            // Chờ tới cuối frame để lấy pose mới nhất có thể.
            yield return new WaitForEndOfFrame();

            Transform globeTransform = view.globe.transform;

            Vector3 toCamera =
                cam.transform.position - globeTransform.position;

            if (toCamera.sqrMagnitude < 0.000001f)
            {
                _running = null;
                yield break;
            }

            toCamera.Normalize();

            Vector3 localDirection =
                view.LatLonToLocal(lat, lon).normalized;

            Vector3 worldDirection =
                globeTransform.TransformDirection(
                    localDirection
                ).normalized;

            // Bước 1: đưa khu vực cần xem về phía camera.
            Quaternion aimRotation =
                Quaternion.FromToRotation(
                    worldDirection,
                    toCamera
                );

            Quaternion targetRotation =
                aimRotation * globeRoot.rotation;

            // Bắc thực tế của Globe, có tính các object cha.
            Vector3 northBefore =
                globeTransform.TransformDirection(
                    Vector3.up
                ).normalized;

            Vector3 northAfter =
                aimRotation * northBefore;

            // Bước 2: căn Bắc lên trên màn hình.
            Vector3 projectedNorth =
                Vector3.ProjectOnPlane(
                    northAfter,
                    toCamera
                );

            Vector3 projectedScreenUp =
                Vector3.ProjectOnPlane(
                    cam.transform.up,
                    toCamera
                );

            if (projectedNorth.sqrMagnitude > 0.000001f &&
                projectedScreenUp.sqrMagnitude > 0.000001f)
            {
                float rollCorrection =
                    Vector3.SignedAngle(
                        projectedNorth,
                        projectedScreenUp,
                        toCamera
                    );

                targetRotation =
                    Quaternion.AngleAxis(
                        rollCorrection,
                        toCamera
                    ) * targetRotation;
            }

            Quaternion startRotation = globeRoot.rotation;

            if (duration <= 0f)
            {
                globeRoot.rotation = targetRotation;
                _running = null;
                yield break;
            }

            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(
                    elapsed / duration
                );

                globeRoot.rotation = Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    Mathf.SmoothStep(0f, 1f, t)
                );

                yield return null;
            }

            globeRoot.rotation = targetRotation;
            _running = null;
        }
    }
}