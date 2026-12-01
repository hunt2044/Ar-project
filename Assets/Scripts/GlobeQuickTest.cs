using UnityEngine;

namespace ARGlobe
{
    /// <summary>
    /// Dev helper only. In the Editor, keys 1-6 call LayerManager.SetView on the
    /// observation views in order. Never auto-rotates the globe.
    /// </summary>
    public class GlobeQuickTest : MonoBehaviour
    {
        [SerializeField] private LayerManager layerManager;

        void Start()
        {
            if (layerManager == null)
            {
                Debug.LogError("Chưa gán LayerManager vào GlobeQuickTest.");
                return;
            }
        }

#if UNITY_EDITOR
        void Update()
        {
            if (layerManager == null || DataStore.Views == null) return;
            for (int i = 0; i < DataStore.Views.Count && i < 6; i++)
            {
                KeyCode key = (KeyCode)((int)KeyCode.Alpha1 + i);
                if (Input.GetKeyDown(key))
                {
                    var v = DataStore.Views[i];
                    layerManager.SetView(v.id);
                    Debug.Log("GlobeQuickTest: SetView(" + v.id + ")");
                }
            }
        }
#endif
    }
}
