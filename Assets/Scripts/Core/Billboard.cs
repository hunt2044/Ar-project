using UnityEngine;

namespace ARGlobe
{
    /// <summary>Nhan thanh pho luon quay mat ve camera.</summary>
    public class Billboard : MonoBehaviour
    {
        Camera _cam;

        void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - _cam.transform.position, _cam.transform.up);
        }
    }
}
