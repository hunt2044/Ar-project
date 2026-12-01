using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Vuforia;

/// <summary>
/// Menu "Tools/AR Globe/Setup Observation UI".
/// Tao EventSystem + StandaloneInputModule, Canvas, dropdown/legend/hint,
/// wires ObservationUI + RegionFacingTracker, va them persistent listener
/// vao DefaultObserverEventHandler cua ImageTarget. Idempotent.
/// </summary>
public static class ARGlobeSetupTool
{
    [MenuItem("Tools/AR Globe/Setup Observation UI", priority = 20)]
    public static void Setup()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var log = new List<string>();

        // EventSystem + StandaloneInputModule (Unity 6 API)
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
            SceneManager.MoveGameObjectToScene(esGo, scene);
            log.Add("Da tao EventSystem + StandaloneInputModule.");
        }

        var canvas = GetOrCreateCanvas(scene, log);

        var managerGo = FindManager(scene);
        if (managerGo == null)
        {
            Debug.LogWarning("[ARGlobeSetup] Khong tim thay GameObject 'Manager' trong scene.");
            return;
        }

        var layerManager = managerGo.GetComponent<LayerManager>();
        if (layerManager == null)
        {
            Debug.LogWarning("[ARGlobeSetup] 'Manager' khong co LayerManager.");
            return;
        }

        // RegionFacingTracker (Part 8)
        var tracker = managerGo.GetComponent<RegionFacingTracker>();
        if (tracker == null)
            tracker = managerGo.AddComponent<RegionFacingTracker>();

        // ObservationUI tren canvas
        var ui = canvas.GetComponent<ObservationUI>();
        if (ui == null) ui = canvas.gameObject.AddComponent<ObservationUI>();
        ui.layerManager = layerManager;
        ui.uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // caption "Lop thong tin"
        var caption = CreateText(canvas.transform, "Caption", "Lớp thông tin", 34,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        caption.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -450);
        ui.caption = caption.GetComponent<RectTransform>();

        // dropdown duoi giua (DefaultControls + built-in sprites)
        var res = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
        };
        var dropdownGo = DefaultControls.CreateDropdown(res);
        dropdownGo.name = "ViewDropdown";
        dropdownGo.transform.SetParent(canvas.transform, false);
        var dd = dropdownGo.GetComponent<Dropdown>();
        dd.GetComponent<Image>().raycastTarget = true;
        var droprt = dropdownGo.GetComponent<RectTransform>();
        droprt.anchorMin = new Vector2(0.5f, 0.5f);
        droprt.anchorMax = new Vector2(0.5f, 0.5f);
        droprt.pivot = new Vector2(0.5f, 0.5f);
        droprt.anchoredPosition = new Vector2(0, -450);
        droprt.sizeDelta = new Vector2(640, 96);
        ui.viewDropdown = dd;

        // legend panel duoi trai
        var legendPanel = CreatePanel(canvas.transform, "LegendPanel",
            new Vector2(0, 1), new Vector2(260, 300));
        legendPanel.GetComponent<RectTransform>().anchoredPosition = new Vector2(40, -80);
        ui.legendPanel = legendPanel.GetComponent<RectTransform>();
        var legendTitle = CreateText(legendPanel.transform, "LegendTitle", "", 26,
            new Vector2(0, 1), new Vector2(0, 1));
        legendTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(12, -12);
        ui.legendTitle = legendTitle.GetComponent<Text>();
        var legendRows = new GameObject("LegendRows");
        legendRows.transform.SetParent(legendPanel.transform, false);
        var lrrt = legendRows.AddComponent<RectTransform>();
        lrrt.anchorMin = Vector2.zero; lrrt.anchorMax = Vector2.one;
        lrrt.offsetMin = new Vector2(10, 60); lrrt.offsetMax = new Vector2(-10, -30);
        ui.legendRows = lrrt;
        var legendNote = CreateText(legendPanel.transform, "LegendNote", "", 16,
            new Vector2(0, 0), new Vector2(0, 0));
        legendNote.GetComponent<RectTransform>().anchoredPosition = new Vector2(12, 10);
        ui.legendNote = legendNote.GetComponent<Text>();
        var legendSource = CreateText(legendPanel.transform, "LegendSource", "", 14,
            new Vector2(0, 0), new Vector2(0, 0));
        legendSource.GetComponent<RectTransform>().anchoredPosition = new Vector2(12, -10);
        ui.legendSource = legendSource.GetComponent<Text>();

        // ghep de theo doi tren giua
        var hintPanel = CreatePanel(canvas.transform, "HintPanel",
            new Vector2(0.5f, 1), new Vector2(500, 40));
        hintPanel.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -80);
        hintPanel.GetComponent<Image>().color = new Color(1, 1, 1, 0.85f);
        ui.hintPanel = hintPanel.GetComponent<RectTransform>();
        var hintText = CreateText(hintPanel.transform, "HintText",
            "Huong camera vao the danh dau", 20, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        ui.hintText = hintText.GetComponent<Text>();

        // them persistent listener vao DefaultObserverEventHandler cua ImageTarget
        var imageTarget = FindImageTarget(scene);
        if (imageTarget != null)
        {
            var handler = imageTarget.GetComponent<DefaultObserverEventHandler>();
            if (handler != null)
            {
                var smoother = Object.FindFirstObjectByType<ARTrackingSmoother>();

                Undo.RecordObject(handler, "Wire AR Globe events");

                if (!HasListener(handler.OnTargetFound, smoother, nameof(ARTrackingSmoother.ResetSmoothing)))
                    UnityEventTools.AddPersistentListener(handler.OnTargetFound, new UnityAction(smoother.ResetSmoothing));
                if (!HasListener(handler.OnTargetFound, ui, nameof(ObservationUI.OnTrackingFound)))
                    UnityEventTools.AddPersistentListener(handler.OnTargetFound, new UnityAction(ui.OnTrackingFound));
                if (!HasListener(handler.OnTargetLost, ui, nameof(ObservationUI.OnTrackingLost)))
                    UnityEventTools.AddPersistentListener(handler.OnTargetLost, new UnityAction(ui.OnTrackingLost));

                EditorUtility.SetDirty(handler);
                log.Add("Da them listener OnTargetFound/OnTargetLost vao DefaultObserverEventHandler.");
            }
            else
            {
                log.Add("Khong tim thay DefaultObserverEventHandler tren ImageTarget.");
            }
        }
        else
        {
            log.Add("Khong tim thay ImageTarget trong scene.");
        }

        EditorUtility.SetDirty(canvas);
        EditorUtility.SetDirty(ui);
        EditorUtility.SetDirty(layerManager);
        EditorUtility.SetDirty(tracker);
        EditorUtility.SetDirty(managerGo);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        foreach (var s in log) Debug.Log("[ARGlobeSetup] " + s);
        Debug.Log("[ARGlobeSetup] Setup xong. Luu scene de luu thay doi.");
    }

    //--------------------------------------------------------------------
    // helpers
    //--------------------------------------------------------------------
    static GameObject GetOrCreateCanvas(Scene scene, List<string> log)
    {
        foreach (var go in scene.GetRootGameObjects())
        {
            var c = go.GetComponent<Canvas>();
            if (c != null) return go;
        }
        var go = new GameObject("ObservationCanvas");
        var c2 = go.AddComponent<Canvas>();
        c2.renderMode = RenderMode.ScreenSpaceOverlay;
        go.AddComponent<CanvasScaler>();
        go.AddComponent<GraphicRaycaster>();
        SceneManager.MoveGameObjectToScene(go, scene);
        log.Add("Da tao ObservationCanvas.");
        return go;
    }

    static GameObject FindManager(Scene scene)
    {
        foreach (var go in scene.GetRootGameObjects())
            if (go.name == "Manager") return go;
        return null;
    }

    static GameObject FindImageTarget(Scene scene)
    {
        foreach (var go in scene.GetRootGameObjects())
            if (go.name == "ImageTarget") return go;
        return null;
    }

    static GameObject CreateText(Transform parent, string name, string text, int size,
        Vector2 pivot, Vector2 anchorMinMax)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMinMax; rt.anchorMax = anchorMinMax; rt.pivot = pivot;
        var t = go.AddComponent<Text>();
        t.text = text;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.raycastTarget = false;
        return go;
    }

    static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMinMax, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMinMax; rt.anchorMax = anchorMinMax; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = new Color(1, 1, 1, 0.8f);
        img.raycastTarget = true;
        return go;
    }

    static bool HasListener(UnityEventBase e, UnityEngine.Object target, string method)
    {
        if (e == null) return false;
        for (int i = 0; i < e.GetPersistentEventCount(); i++)
            if (e.GetPersistentTarget(i) == target && e.GetPersistentMethodName(i) == method)
                return true;
        return false;
    }
}
