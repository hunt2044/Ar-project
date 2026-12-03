using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using ARGlobe;
// KHONG them "using Vuforia;" va "using System;" (gay mo ho Image / Object).
// Vuforia.ImageTargetBehaviour viet day du (namespace Vuforia).
// DefaultObserverEventHandler nam o namespace GLOBAL (assembly VuforiaScripts) -> viet KHONG co tien to "Vuforia.".
using Image = UnityEngine.UI.Image;
using Object = UnityEngine.Object;

/// <summary>
/// Cong cu Editor (chi chay trong Unity Editor, khong vao ban build):
///   Tools/AR Globe/Setup Observation UI : tao Canvas + EventSystem, gan ObservationUI (+ font Barlow/Plex Mono),
///                                         RegionFacingTracker va listener tracking. UI do ObservationUI tu dung
///                                         luc chay. Chay lai nhieu lan van an toan.
///   Tools/AR Globe/Validate Data        : doc Assets/Resources/*.json va in so lieu kiem tra.
/// </summary>
public static class ARGlobeSetupTool
{
    const string CanvasName = "ObservationCanvas";
    static readonly string[] ManagedNames = { "SafeArea", "Caption", "ViewDropdown", "LegendPanel", "HintPanel", "ARGlobeUI" };
    const string FontRegularPath = "Assets/Fonts/Barlow-Regular.ttf";
    const string FontSemiBoldPath = "Assets/Fonts/Barlow-SemiBold.ttf";
    const string FontMonoPath = "Assets/Fonts/IBMPlexMono-Medium.ttf";


    //====================================================================
    // SETUP
    //====================================================================
    [MenuItem("Tools/AR Globe/Setup Observation UI", priority = 20)]
    public static void Setup()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var log = new List<string>();

        // 0. Kiem tra truoc, chua tao gi
        var managerGo = FindRoot(scene, "Manager");
        if (managerGo == null)
        {
            Debug.LogError("[ARGlobeSetup] Khong tim thay GameObject goc ten 'Manager' trong scene. Khong thay doi gi.");
            return;
        }
        var layerManager = managerGo.GetComponent<LayerManager>();
        if (layerManager == null)
        {
            Debug.LogError("[ARGlobeSetup] 'Manager' khong co LayerManager. Khong thay doi gi.");
            return;
        }

        Undo.SetCurrentGroupName("AR Globe Setup Observation UI");
        int undoGroup = Undo.GetCurrentGroup();
        
        // 1. EventSystem (Input Manager cu -> StandaloneInputModule)
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(esGo, scene);
            Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
            log.Add("Da tao EventSystem + StandaloneInputModule.");
        }

        // 2. Canvas
        var canvasGo = GetOrCreateCanvas(scene, log);

        // 3. Xoa UI cu do ban Setup truoc dung trong scene (UI moi do ObservationUI tu dung luc chay)
        int removed = RemoveManagedChildren(canvasGo.transform);
        if (removed > 0) log.Add("Da xoa " + removed + " doi tuong UI cu (UI moi duoc dung bang code luc chay).");

        // 4. ObservationUI tren Canvas + font Barlow / IBM Plex Mono
        var ui = canvasGo.GetComponent<ObservationUI>();
        if (ui == null) ui = Undo.AddComponent<ObservationUI>(canvasGo);
        Undo.RecordObject(ui, "Wire ObservationUI");
        ui.layerManager = layerManager;
        ui.fontRegular = AssetDatabase.LoadAssetAtPath<Font>(FontRegularPath);
        ui.fontSemiBold = AssetDatabase.LoadAssetAtPath<Font>(FontSemiBoldPath);
        ui.fontMono = AssetDatabase.LoadAssetAtPath<Font>(FontMonoPath);
        if (ui.fontRegular == null || ui.fontSemiBold == null || ui.fontMono == null)
            log.Add("CANH BAO: thieu font (" + FontRegularPath + ", " + FontSemiBoldPath + ", " + FontMonoPath + ") -> phan thieu dung font mac dinh Unity.");
        else
            log.Add("Da gan font Barlow Regular + SemiBold + IBM Plex Mono.");
        EditorUtility.SetDirty(ui);

        // 5. RegionFacingTracker tren Manager
        var tracker = managerGo.GetComponent<RegionFacingTracker>();
        if (tracker == null)
        {
            tracker = Undo.AddComponent<RegionFacingTracker>(managerGo);
            log.Add("Da them RegionFacingTracker vao Manager.");
        }

        // 6. Listener tracking tren DefaultObserverEventHandler cua ImageTarget
        WireTrackingEvents(ui, log);

        EditorUtility.SetDirty(canvasGo);
        EditorUtility.SetDirty(managerGo);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);

        foreach (var s in log) Debug.Log("[ARGlobeSetup] " + s);
        Debug.Log("[ARGlobeSetup] Setup xong. Nhan Ctrl+S de luu scene.");
    }

    //--------------------------------------------------------------------
    static GameObject GetOrCreateCanvas(Scene scene, List<string> log)
    {
        GameObject go = FindRoot(scene, CanvasName);
        if (go == null)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponent<Canvas>() != null && root.GetComponent<ObservationUI>() != null) { go = root; break; }
        }
        if (go == null)
        {
            go = new GameObject(CanvasName, typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(go, scene);
            Undo.RegisterCreatedObjectUndo(go, "Create ObservationCanvas");
            log.Add("Da tao " + CanvasName + ".");
        }

        var canvas = go.GetComponent<Canvas>();
        if (canvas == null) canvas = Undo.AddComponent<Canvas>(go);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = go.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = Undo.AddComponent<CanvasScaler>(go);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (go.GetComponent<GraphicRaycaster>() == null) Undo.AddComponent<GraphicRaycaster>(go);
        return go;
    }

    static int RemoveManagedChildren(Transform canvas)
    {
        var toRemove = new List<GameObject>();
        foreach (Transform child in canvas)
            foreach (var n in ManagedNames)
                if (child.name == n) { toRemove.Add(child.gameObject); break; }
        foreach (var go in toRemove) Undo.DestroyObjectImmediate(go);
        return toRemove.Count;
    }

    //====================================================================
    // TRACKING EVENTS
    //====================================================================
    static void WireTrackingEvents(ObservationUI ui, List<string> log)
    {
        var target = Object.FindFirstObjectByType<Vuforia.ImageTargetBehaviour>();
        if (target == null) { log.Add("CANH BAO: khong tim thay ImageTarget trong scene; chua gan listener tracking."); return; }

        var handler = target.GetComponent<DefaultObserverEventHandler>();
        if (handler == null) { log.Add("CANH BAO: ImageTarget khong co DefaultObserverEventHandler; chua gan listener tracking."); return; }

        Undo.RecordObject(handler, "Wire AR Globe tracking events");
        int added = 0;

        var smoother = Object.FindFirstObjectByType<ARTrackingSmoother>();
        if (smoother != null)
        {
            if (!HasListener(handler.OnTargetFound, smoother, "ResetSmoothing"))
            { UnityEventTools.AddPersistentListener(handler.OnTargetFound, new UnityAction(smoother.ResetSmoothing)); added++; }
        }
        else
        {
            log.Add("CANH BAO: khong tim thay ARTrackingSmoother; bo qua listener ResetSmoothing.");
        }

        if (!HasListener(handler.OnTargetFound, ui, "OnTrackingFound"))
        { UnityEventTools.AddPersistentListener(handler.OnTargetFound, new UnityAction(ui.OnTrackingFound)); added++; }
        if (!HasListener(handler.OnTargetLost, ui, "OnTrackingLost"))
        { UnityEventTools.AddPersistentListener(handler.OnTargetLost, new UnityAction(ui.OnTrackingLost)); added++; }

        EditorUtility.SetDirty(handler);
        log.Add(added > 0
            ? "Da them " + added + " listener vao DefaultObserverEventHandler (" + target.name + ")."
            : "Listener tracking da co san, khong them trung.");
    }

    static bool HasListener(UnityEventBase e, Object target, string method)
    {
        if (e == null) return false;
        for (int i = 0; i < e.GetPersistentEventCount(); i++)
            if (e.GetPersistentTarget(i) == target && e.GetPersistentMethodName(i) == method)
                return true;
        return false;
    }

    //====================================================================
    // VALIDATE DATA
    //====================================================================
    [MenuItem("Tools/AR Globe/Validate Data", priority = 21)]
    public static void ValidateData()
    {
        try { DataStore.Load(); }
        catch (System.Exception ex)
        {
            Debug.LogError("[ARGlobeValidate] Khong doc duoc du lieu: " + ex.Message);
            return;
        }

        int countries = DataStore.Countries != null ? DataStore.Countries.Length : 0;
        int cities = DataStore.Cities != null ? DataStore.Cities.Length : 0;
        int sgkCities = 0, eu = 0, euYear = 0, asiaUnits = 0;
        var asiaByRegion = new SortedDictionary<string, int>();
        var sgkByRegion = new SortedDictionary<string, SortedDictionary<int, int>>();

        if (DataStore.Countries != null)
            foreach (var c in DataStore.Countries)
            {
                if (c.eu_member == 1) { eu++; if (c.eu_join_year > 0) euYear++; }
                if (!string.IsNullOrEmpty(c.asia_region) && string.IsNullOrEmpty(c.display_as))
                {
                    asiaUnits++;
                    int n; asiaByRegion.TryGetValue(c.asia_region, out n); asiaByRegion[c.asia_region] = n + 1;
                }
            }

        if (DataStore.Cities != null)
            foreach (var city in DataStore.Cities)
            {
                if (city.sgk != 1) continue;
                sgkCities++;
                string reg = city.region_sgk ?? "";
                SortedDictionary<int, int> lv;
                if (!sgkByRegion.TryGetValue(reg, out lv)) { lv = new SortedDictionary<int, int>(); sgkByRegion[reg] = lv; }
                int n; lv.TryGetValue(city.sgk_level, out n); lv[city.sgk_level] = n + 1;
            }

        int regions = DataStore.Regions != null ? DataStore.Regions.Length : 0;
        int parallels = DataStore.Parallels != null ? DataStore.Parallels.Length : 0;
        int views = DataStore.Views != null ? DataStore.Views.Count : 0;
        int levelSets = DataStore.CityLevelSets != null ? DataStore.CityLevelSets.Length : 0;

        var sb = new StringBuilder();
        int bad = 0;
        sb.AppendLine("[ARGlobeValidate] Ket qua kiem tra du lieu:");
        bad += Check(sb, "Countries", countries, 242);
        bad += Check(sb, "Cities", cities, 507);
        bad += Check(sb, "SGK cities (sgk=1)", sgkCities, 101);
        bad += Check(sb, "EU members", eu, 27);
        bad += Check(sb, "EU members co nam gia nhap", euYear, 27);
        bad += Check(sb, "Asia units (asia_region, khong display_as)", asiaUnits, 49);
        bad += Check(sb, "Regions", regions, 7);
        bad += Check(sb, "Parallels", parallels, 5);
        bad += Check(sb, "Observation views", views, 6);
        bad += Check(sb, "cityLevelSets", levelSets, 5);
        sb.AppendLine("  cityFilter = " + DataStore.CityFilter + (DataStore.CityFilter == "sgk" ? "  OK" : "  (mong doi: sgk)"));

        sb.Append("  Asia theo khu vuc:");
        foreach (var kv in asiaByRegion) sb.Append(" " + kv.Key + "=" + kv.Value + ";");
        sb.AppendLine();
        sb.AppendLine("  SGK cities theo vung/nhom:");
        foreach (var kv in sgkByRegion)
        {
            sb.Append("    " + kv.Key + ":");
            foreach (var lv in kv.Value) sb.Append(" L" + lv.Key + "=" + lv.Value);
            sb.AppendLine();
        }

        if (bad == 0) Debug.Log(sb.Append("  => TAT CA OK").ToString());
        else Debug.LogWarning(sb.Append("  => " + bad + " muc KHONG khop").ToString());
    }

    static int Check(StringBuilder sb, string label, int actual, int expected)
    {
        bool ok = actual == expected;
        sb.AppendLine("  " + label + ": " + actual + (ok ? "  OK" : "  (mong doi " + expected + ")"));
        return ok ? 0 : 1;
    }

    //====================================================================
    // HELPERS
    //====================================================================
    static GameObject FindRoot(Scene scene, string name)
    {
        foreach (var go in scene.GetRootGameObjects())
            if (go.name == name) return go;
        return null;
    }





}
