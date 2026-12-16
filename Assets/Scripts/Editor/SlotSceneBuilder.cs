#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using SlotGame.Audio;
using SlotGame.Core;
using SlotGame.Machine;
using SlotGame.Reels;
using SlotGame.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlotGame.Editor
{
    /// <summary>
    /// Editor utility that constructs or repairs the PaytableConfig, Animations, Prefabs,
    /// and MainScene hierarchy, and provides a one-click / CLI WebGL build entry point.
    /// </summary>
    public static class SlotSceneBuilder
    {
        private const string PaytableAssetPath = "Assets/PaytableConfig.asset";
        private const string MainScenePath = "Assets/Scenes/MainScene.unity";
        private const string TilePrefabPath = "Assets/Prefabs/ReelSymbolTile.prefab";
        private const string ReelPrefabPath = "Assets/Prefabs/SlotReel.prefab";
        private const string WebGLOutputDir = "Build/WebGL";

        [MenuItem("Tools/Slot Machine/Rebuild Scene & Prefabs", priority = 1)]
        public static void RebuildAll()
        {
            EnsureDirectories();
            PaytableConfigAsset paytable = CreateOrUpdatePaytableAsset();
            AnimatorController leverAnim = CreateOrUpdateLeverAnimator();
            GameObject tilePrefab = CreateOrUpdateTilePrefab();
            GameObject reelPrefab = CreateOrUpdateReelPrefab(tilePrefab);
            BuildMainScene(paytable, leverAnim, reelPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SlotSceneBuilder] Rebuilt PaytableConfig, Animations, Prefabs, and MainScene successfully.");
        }

        [MenuItem("Tools/Slot Machine/Build WebGL (Build/WebGL)", priority = 2)]
        public static void BuildWebGL()
        {
            if (!File.Exists(MainScenePath))
            {
                RebuildAll();
            }

            Directory.CreateDirectory(WebGLOutputDir);

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.runInBackground = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = WebGLOutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                PatchWebGLIndexHtml(Path.Combine(WebGLOutputDir, "index.html"));
                Debug.Log("[SlotSceneBuilder] WebGL build succeeded at: " + Path.GetFullPath(WebGLOutputDir));
            }
            else
            {
                Debug.LogError("[SlotSceneBuilder] WebGL build failed: " + report.summary.result);
            }
        }

        private static void PatchWebGLIndexHtml(string indexPath)
        {
            if (!File.Exists(indexPath)) return;
            string html = File.ReadAllText(indexPath);
            html = html.Replace(
                "fullscreenContainer.style.width = \"1280px\";\n        fullscreenContainer.style.height = \"720px\";",
                "fullscreenContainer.style.width = \"min(1280px, 96vw)\";\n        fullscreenContainer.style.height = \"min(720px, calc(96vw * 9 / 16), 88vh)\";");
            html = html.Replace(
                "fullscreenContainer.style.width = \"1280px\";\r\n        fullscreenContainer.style.height = \"720px\";",
                "fullscreenContainer.style.width = \"min(1280px, 96vw)\";\r\n        fullscreenContainer.style.height = \"min(720px, calc(96vw * 9 / 16), 88vh)\";");
            html = html.Replace(
                "}).then((unityInstance) => {",
                "}).then((unityInstance) => {\n                loadingContainer.style.display = \"none\";");
            File.WriteAllText(indexPath, html);
        }

        /// <summary>
        /// Batchmode CLI entry point:
        /// Unity.exe -batchmode -quit -projectPath . -executeMethod SlotGame.Editor.SlotSceneBuilder.BuildAndExportWebGL
        /// </summary>
        public static void BuildAndExportWebGL()
        {
            RebuildAll();
            BuildWebGL();
        }

        private static void EnsureDirectories()
        {
            string[] dirs =
            {
                "Assets/Prefabs",
                "Assets/Animations",
                "Assets/Scenes",
                WebGLOutputDir
            };
            foreach (string d in dirs)
            {
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
            }
        }

        private static PaytableConfigAsset CreateOrUpdatePaytableAsset()
        {
            PaytableConfigAsset asset = AssetDatabase.LoadAssetAtPath<PaytableConfigAsset>(PaytableAssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<PaytableConfigAsset>();
                AssetDatabase.CreateAsset(asset, PaytableAssetPath);
            }

            asset.PopulateDefaultsIfEmpty(ResolveSymbolSprite);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Sprite ResolveSymbolSprite(SymbolType type)
        {
            switch (type)
            {
                case SymbolType.Seven: return LoadSprite("Assets/UI/Symbols/slot-symbol1.png");
                case SymbolType.Cherry: return LoadSprite("Assets/UI/Symbols/slot-symbol2.png");
                case SymbolType.Bell: return LoadSprite("Assets/UI/Symbols/slot-symbol3.png");
                case SymbolType.TripleBar: return LoadSprite("Assets/UI/Symbols/slot-symbol4.png");
                case SymbolType.WildStar: return LoadSprite("Assets/UI/Symbols/slot-symbol5-wild.png");
                default: return null;
            }
        }

        private static AnimatorController CreateOrUpdateLeverAnimator()
        {
            string controllerPath = "Assets/Animations/LeverController.controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                controller.AddParameter("Pull", AnimatorControllerParameterType.Trigger);

                AnimationClip idleClip = new AnimationClip { name = "LeverIdle" };
                AssetDatabase.CreateAsset(idleClip, "Assets/Animations/LeverIdle.anim");

                AnimationClip pullClip = new AnimationClip { name = "LeverPull" };
                var curveY = AnimationCurve.EaseInOut(0f, 1f, 0.14f, 0.92f);
                curveY.AddKey(0.36f, 1f);
                pullClip.SetCurve("", typeof(Transform), "localScale.y", curveY);
                AssetDatabase.CreateAsset(pullClip, "Assets/Animations/LeverPull.anim");

                var sm = controller.layers[0].stateMachine;
                var idleState = sm.AddState("Idle");
                idleState.motion = idleClip;
                sm.defaultState = idleState;

                var pullState = sm.AddState("Pull");
                pullState.motion = pullClip;

                var toPull = idleState.AddTransition(pullState);
                toPull.AddCondition(AnimatorConditionMode.If, 0f, "Pull");
                toPull.hasExitTime = false;
                toPull.duration = 0.02f;

                var toIdle = pullState.AddTransition(idleState);
                toIdle.hasExitTime = true;
                toIdle.exitTime = 0.95f;
                toIdle.duration = 0.05f;
            }
            return controller;
        }

        private static GameObject CreateOrUpdateTilePrefab()
        {
            GameObject root = new GameObject("ReelSymbolTile", typeof(RectTransform));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(96f, 96f);

            GameObject glowGo = new GameObject("GlowBackdrop", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(root.transform, false);
            RectTransform glowRt = glowGo.GetComponent<RectTransform>();
            glowRt.anchorMin = Vector2.zero;
            glowRt.anchorMax = Vector2.one;
            glowRt.offsetMin = new Vector2(-4f, -4f);
            glowRt.offsetMax = new Vector2(4f, 4f);
            Image glowImg = glowGo.GetComponent<Image>();
            glowImg.color = new Color(1f, 0.9f, 0.25f, 0.4f);
            glowImg.enabled = false;

            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(root.transform, false);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.sprite = ResolveSymbolSprite(SymbolType.Seven);

            ReelSymbolView view = root.AddComponent<ReelSymbolView>();
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("iconImage").objectReferenceValue = iconImg;
            so.FindProperty("glowBackdrop").objectReferenceValue = glowImg;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, TilePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(TilePrefabPath);
        }

        private static GameObject CreateOrUpdateReelPrefab(GameObject tilePrefab)
        {
            GameObject root = new GameObject("SlotReel", typeof(RectTransform), typeof(RectMask2D));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(108f, 210f);

            List<ReelSymbolView> tiles = new List<ReelSymbolView>(5);
            for (int i = 0; i < 5; i++)
            {
                GameObject tileGo = (GameObject)PrefabUtility.InstantiatePrefab(tilePrefab, root.transform);
                tileGo.name = "Tile_" + i;
                ReelSymbolView tile = tileGo.GetComponent<ReelSymbolView>();
                tile.RectTransform.anchoredPosition = new Vector2(0f, (i - 2) * 104f);
                tiles.Add(tile);
            }

            SlotReel reel = root.AddComponent<SlotReel>();
            SerializedObject so = new SerializedObject(reel);
            SerializedProperty listProp = so.FindProperty("symbolTiles");
            listProp.ClearArray();
            for (int i = 0; i < tiles.Count; i++)
            {
                listProp.InsertArrayElementAtIndex(i);
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = tiles[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, ReelPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(ReelPrefabPath);
        }

        private static void BuildMainScene(PaytableConfigAsset paytable, AnimatorController leverAnim, GameObject reelPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Font font = FontUtility.GetDefaultFont();

            // 1. Camera
            GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            Camera cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.05f, 0.16f);
            cam.orthographic = true;

            // 2. EventSystem
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            // 3. AudioManager
            GameObject audioGo = new GameObject("AudioManager", typeof(AudioManager));
            AudioManager audioMgr = audioGo.GetComponent<AudioManager>();
            audioMgr.SetClips(
                LoadClip("Assets/Sounds/sfx_button_click.wav"),
                LoadClip("Assets/Sounds/sfx_lever_pull.wav"),
                LoadClip("Assets/Sounds/sfx_reel_spin.wav"),
                LoadClip("Assets/Sounds/sfx_reel_stop.wav"),
                LoadClip("Assets/Sounds/sfx_win_small.wav"),
                LoadClip("Assets/Sounds/sfx_win_jackpot.wav"),
                LoadClip("Assets/Sounds/sfx_bonus_trigger.wav"),
                LoadClip("Assets/Sounds/sfx_no_credits.wav"));
            EditorUtility.SetDirty(audioMgr);

            // 4. Canvas
            GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            // Background
            Image bgImg = CreateImage("Background", canvasGo.transform, Vector2.zero, new Vector2(1280f, 720f), LoadSprite("Assets/UI/Backgrounds/bg_gradient.png"));
            bgImg.raycastTarget = false;
            StretchFull(bgImg.rectTransform);

            // Cabinet Root (scaled 0.84 so 816x624 native pixels fit 1280x720 cleanly)
            GameObject cabinetRoot = CreateUINode("CabinetRoot", canvasGo.transform, new Vector2(0f, 34f), new Vector2(816f, 624f));
            cabinetRoot.transform.localScale = new Vector3(0.84f, 0.84f, 1f);

            // Reel Backdrops (slot-machine5)
            Image reelBackImg = CreateImage("ReelWindowsBackdrop", cabinetRoot.transform, Vector2.zero, new Vector2(816f, 624f), LoadSprite("Assets/UI/Cabinet/slot-machine5.png"));
            reelBackImg.raycastTarget = false;

            // 3 Masked Reels at exact pixel centers of slot-machine4/5
            GameObject reelsContainer = CreateUINode("ReelsContainer", cabinetRoot.transform, Vector2.zero, new Vector2(816f, 624f));
            ReelManager reelManager = reelsContainer.AddComponent<ReelManager>();
            float[] reelX = { -125.5f, 4.5f, 134.5f };
            SlotReel[] sceneReels = new SlotReel[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject rGo = (GameObject)PrefabUtility.InstantiatePrefab(reelPrefab, reelsContainer.transform);
                rGo.name = "Reel_" + i;
                SlotReel r = rGo.GetComponent<SlotReel>();
                RectTransform rrt = r.GetComponent<RectTransform>();
                rrt.anchoredPosition = new Vector2(reelX[i], -38.5f);
                rrt.sizeDelta = new Vector2(108f, 210f);
                sceneReels[i] = r;
            }
            reelManager.Initialize(paytable, new PaytableEvaluator(paytable.ToDefinitions()), sceneReels);

            // Payline Highlight bar
            Image paylineHighlight = CreateImage("PaylineHighlight", cabinetRoot.transform, new Vector2(4.5f, -38.5f), new Vector2(396f, 108f), null);
            paylineHighlight.color = new Color(1f, 0.85f, 0.15f, 0f);
            paylineHighlight.raycastTarget = false;

            // Cabinet Foreground Mask (slot-machine4)
            Image cabinetMask = CreateImage("CabinetForeground", cabinetRoot.transform, Vector2.zero, new Vector2(816f, 624f), LoadSprite("Assets/UI/Cabinet/slot-machine4.png"));
            cabinetMask.raycastTarget = false;

            // Lever (slot-machine2 UP / slot-machine3 DOWN) + dedicated right-side clickable hitbox
            Image leverImg = CreateImage("LeverHandle", cabinetRoot.transform, Vector2.zero, new Vector2(816f, 624f), LoadSprite("Assets/UI/Cabinet/slot-machine2.png"));
            leverImg.raycastTarget = false;
            Animator leverAnimator = leverImg.gameObject.AddComponent<Animator>();
            leverAnimator.runtimeAnimatorController = leverAnim;

            Image leverHitbox = CreateImage("LeverHitbox", cabinetRoot.transform, new Vector2(310f, -110f), new Vector2(120f, 360f), null);
            leverHitbox.color = new Color(1f, 1f, 1f, 0f);
            leverHitbox.raycastTarget = true;
            LeverController leverCtrl = leverHitbox.gameObject.AddComponent<LeverController>();
            leverCtrl.Configure(leverImg, LoadSprite("Assets/UI/Cabinet/slot-machine2.png"), LoadSprite("Assets/UI/Cabinet/slot-machine3.png"), leverAnimator);

            // Status Ticker on lower cabinet apron
            Image statusBox = CreateImage("StatusBox", canvasGo.transform, new Vector2(0f, -278f), new Vector2(580f, 76f), LoadSprite("Assets/UI/Panels/slot_machine_Middle_box.png"));
            Text statusText = CreateText("StatusText", statusBox.transform, Vector2.zero, new Vector2(520f, 52f), "PULL LEVER OR PRESS SPIN!", 22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, font);

            // Free Spins Banner above cabinet
            Image freeBannerImg = CreateImage("FreeSpinsBanner", canvasGo.transform, new Vector2(0f, 326f), new Vector2(420f, 44f), null);
            freeBannerImg.color = new Color(0.95f, 0.45f, 0.08f, 0.92f);
            Text freeBadgeText = CreateText("FreeSpinsText", freeBannerImg.transform, Vector2.zero, new Vector2(400f, 38f), "FREE SPINS: 0", 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, font);
            freeBannerImg.gameObject.SetActive(false);

            // Floating Win Text
            Text floatingWinText = CreateText("FloatingWinText", canvasGo.transform, new Vector2(0f, 40f), new Vector2(420f, 80f), "+500G!", 44, FontStyle.Bold, new Color(1f, 0.85f, 0.15f), TextAnchor.MiddleCenter, font);
            Outline floatOutline = floatingWinText.gameObject.AddComponent<Outline>();
            floatOutline.effectColor = Color.black;
            floatOutline.effectDistance = new Vector2(2f, -2f);

            WinEffectController winEffects = canvasGo.AddComponent<WinEffectController>();
            winEffects.Configure(paylineHighlight, floatingWinText, null);

            // LEFT HUD COLUMN (Credits, Bet Selector, Last Win)
            GameObject leftCol = CreateUINode("LeftHudColumn", canvasGo.transform, new Vector2(-470f, 10f), new Vector2(280f, 520f));
            Text creditsText = CreateStatBox(leftCol.transform, "CreditsBox", new Vector2(0f, 160f), "CREDITS", "1,000G", font);

            Image betBox = CreateImage("BetBox", leftCol.transform, new Vector2(0f, 10f), new Vector2(268f, 130f), LoadSprite("Assets/UI/Panels/slot_machine_Middle_box.png"));
            CreateText("BetTitle", betBox.transform, new Vector2(0f, 30f), new Vector2(200f, 30f), "BET AMOUNT", 16, FontStyle.Bold, new Color(1f, 0.84f, 0.35f), TextAnchor.MiddleCenter, font);
            Text betText = CreateText("BetValue", betBox.transform, new Vector2(0f, -12f), new Vector2(120f, 40f), "10G", 28, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, font);

            Button prevBetBtn = CreateSpriteStateButton(
                "PrevBetButton", betBox.transform, new Vector2(-82f, -12f), new Vector2(54f, 54f),
                "Assets/UI/Buttons/btn_prev_normal.png",
                "Assets/UI/Buttons/btn_prev_hover.png",
                "Assets/UI/Buttons/btn_prev_pressed.png",
                "Assets/UI/Buttons/btn_prev_disabled.png");

            Button nextBetBtn = CreateSpriteStateButton(
                "NextBetButton", betBox.transform, new Vector2(82f, -12f), new Vector2(54f, 54f),
                "Assets/UI/Buttons/btn_next_normal.png",
                "Assets/UI/Buttons/btn_next_hover.png",
                "Assets/UI/Buttons/btn_next_pressed.png",
                "Assets/UI/Buttons/btn_next_disabled.png");

            Text winText = CreateStatBox(leftCol.transform, "WinBox", new Vector2(0f, -140f), "LAST WIN", "0G", font);

            // RIGHT CONTROLS COLUMN (Spin, Double Up, Auto, Turbo, Paytable, Mute, Refill)
            GameObject rightCol = CreateUINode("RightControlsColumn", canvasGo.transform, new Vector2(470f, 10f), new Vector2(280f, 540f));

            Button spinBtn = CreateStyledButton("SpinButton", rightCol.transform, new Vector2(0f, 175f), new Vector2(240f, 84f), new Color(0.92f, 0.32f, 0.12f), "SPIN", 30, font, out Text spinLbl);
            Button doubleUpBtn = CreateStyledButton("DoubleUpButton", rightCol.transform, new Vector2(0f, 82f), new Vector2(240f, 52f), new Color(0.82f, 0.62f, 0.12f), "DOUBLE UP? (2x)", 19, font, out _);
            doubleUpBtn.gameObject.SetActive(false);

            Button autoBtn = CreateStyledButton("AutoSpinButton", rightCol.transform, new Vector2(0f, 16f), new Vector2(240f, 52f), new Color(0.20f, 0.22f, 0.45f), "AUTO: OFF", 20, font, out Text autoLbl);
            Button turboBtn = CreateStyledButton("TurboButton", rightCol.transform, new Vector2(0f, -48f), new Vector2(240f, 52f), new Color(0.20f, 0.22f, 0.45f), "TURBO: OFF", 20, font, out Text turboLbl);
            Button paytableBtn = CreateStyledButton("PaytableButton", rightCol.transform, new Vector2(0f, -112f), new Vector2(240f, 52f), new Color(0.28f, 0.18f, 0.50f), "PAYTABLE & RULES", 18, font, out _);
            Button muteBtn = CreateStyledButton("MuteButton", rightCol.transform, new Vector2(0f, -176f), new Vector2(240f, 52f), new Color(0.18f, 0.18f, 0.35f), "SFX: ON", 20, font, out Text muteLbl);
            Button refillBtn = CreateStyledButton("RefillButton", rightCol.transform, new Vector2(0f, -240f), new Vector2(240f, 50f), new Color(0.18f, 0.62f, 0.32f), "+500G FREE REFILL", 18, font, out _);
            refillBtn.gameObject.SetActive(false);

            SlotHudView hudView = canvasGo.AddComponent<SlotHudView>();
            hudView.Configure(
                creditsText, betText, winText, statusText, freeBadgeText, freeBannerImg.gameObject,
                spinBtn, spinLbl, prevBetBtn, nextBetBtn, paytableBtn,
                autoBtn, autoLbl, turboBtn, turboLbl, muteBtn, muteLbl, doubleUpBtn, refillBtn);

            // PAYTABLE MODAL (popup.png + btn_close)
            PaytableModalView paytableModal = BuildPaytableModal(canvasGo.transform, font);

            // YES/NO CONFIRM MODAL (popup.png + btn_yes / btn_no)
            ConfirmModalView confirmModal = BuildConfirmModal(canvasGo.transform, font);

            // SLOT MACHINE CONTROLLER
            GameObject machineGo = new GameObject("SlotMachineController", typeof(SlotMachineController));
            SlotMachineController controller = machineGo.GetComponent<SlotMachineController>();
            controller.ConfigureReferences(paytable, reelManager, leverCtrl, hudView, paytableModal, confirmModal, winEffects);

            EditorUtility.SetDirty(reelManager);
            EditorUtility.SetDirty(leverCtrl);
            EditorUtility.SetDirty(winEffects);
            EditorUtility.SetDirty(hudView);
            EditorUtility.SetDirty(paytableModal);
            EditorUtility.SetDirty(confirmModal);
            EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);

            var buildScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };
            EditorBuildSettings.scenes = buildScenes.ToArray();
        }

        private static PaytableModalView BuildPaytableModal(Transform parent, Font font)
        {
            GameObject overlay = CreateModalOverlay("PaytableModal", parent);
            Image panel = CreateImage("PopupPanel", overlay.transform, Vector2.zero, new Vector2(820f, 520f), LoadSprite("Assets/UI/Panels/popup.png"));
            CreateText("Title", panel.transform, new Vector2(0f, 200f), new Vector2(640f, 48f), "PAYTABLE & BONUS RULES", 30, FontStyle.Bold, new Color(1f, 0.85f, 0.25f), TextAnchor.MiddleCenter, font);

            Button closeBtn = CreateSpriteStateButton(
                "CloseButton", panel.transform, new Vector2(360f, 210f), new Vector2(64f, 64f),
                "Assets/UI/Buttons/btn_close_normal.png",
                "Assets/UI/Buttons/btn_close_hover.png",
                "Assets/UI/Buttons/btn_close_pressed.png",
                "Assets/UI/Buttons/btn_close_disabled.png");

            List<Image> icons = new List<Image>();
            List<Text> labels = new List<Text>();
            for (int i = 0; i < 5; i++)
            {
                float y = 128f - i * 62f;
                Image icon = CreateImage("SymbolIcon_" + i, panel.transform, new Vector2(-310f, y), new Vector2(52f, 52f), null);
                icon.preserveAspect = true;
                Text rowTxt = CreateText("SymbolRule_" + i, panel.transform, new Vector2(36f, y), new Vector2(620f, 56f), "", 21, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft, font);
                rowTxt.supportRichText = true;
                icons.Add(icon);
                labels.Add(rowTxt);
            }

            Text statsTxt = CreateText("StatsText", panel.transform, new Vector2(0f, -205f), new Vector2(720f, 40f), "", 16, FontStyle.Normal, new Color(0.78f, 0.82f, 1f), TextAnchor.MiddleCenter, font);

            PaytableModalView modal = parent.gameObject.AddComponent<PaytableModalView>();
            modal.Configure(overlay, closeBtn, statsTxt, icons, labels);
            return modal;
        }

        private static ConfirmModalView BuildConfirmModal(Transform parent, Font font)
        {
            GameObject overlay = CreateModalOverlay("ConfirmModal", parent);
            Image panel = CreateImage("ConfirmPanel", overlay.transform, Vector2.zero, new Vector2(680f, 380f), LoadSprite("Assets/UI/Panels/popup.png"));

            Text title = CreateText("ConfirmTitle", panel.transform, new Vector2(0f, 118f), new Vector2(580f, 48f), "CONFIRM", 30, FontStyle.Bold, new Color(1f, 0.85f, 0.25f), TextAnchor.MiddleCenter, font);
            Text body = CreateText("ConfirmBody", panel.transform, new Vector2(0f, 16f), new Vector2(560f, 110f), "", 22, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter, font);

            Button yesBtn = CreateSpriteStateButton(
                "YesButton", panel.transform, new Vector2(-135f, -108f), new Vector2(200f, 76f),
                "Assets/UI/Buttons/btn_yes_normal.png",
                "Assets/UI/Buttons/btn_yes_hover.png",
                "Assets/UI/Buttons/btn_yes_pressed.png",
                null);

            Button noBtn = CreateSpriteStateButton(
                "NoButton", panel.transform, new Vector2(135f, -108f), new Vector2(200f, 76f),
                "Assets/UI/Buttons/btn_no_normal.png",
                "Assets/UI/Buttons/btn_no_hover.png",
                "Assets/UI/Buttons/btn_no_pressed.png",
                null);

            ConfirmModalView modal = parent.gameObject.AddComponent<ConfirmModalView>();
            modal.Configure(overlay, title, body, yesBtn, noBtn);
            return modal;
        }

        private static GameObject CreateModalOverlay(string name, Transform parent)
        {
            GameObject overlay = CreateUINode(name, parent, Vector2.zero, Vector2.zero);
            StretchFull(overlay.GetComponent<RectTransform>());
            Image dim = overlay.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0.05f, 0.72f);
            return overlay;
        }

        private static Text CreateStatBox(Transform parent, string name, Vector2 pos, string title, string initialVal, Font font)
        {
            Image box = CreateImage(name, parent, pos, new Vector2(268f, 120f), LoadSprite("Assets/UI/Panels/slot_machine_Middle_box.png"));
            CreateText("Title", box.transform, new Vector2(0f, 26f), new Vector2(220f, 30f), title, 16, FontStyle.Bold, new Color(1f, 0.84f, 0.35f), TextAnchor.MiddleCenter, font);
            return CreateText("Value", box.transform, new Vector2(0f, -14f), new Vector2(220f, 44f), initialVal, 28, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, font);
        }

        private static Button CreateSpriteStateButton(string name, Transform parent, Vector2 pos, Vector2 size, string normalPath, string hoverPath, string pressedPath, string disabledPath)
        {
            Image img = CreateImage(name, parent, pos, size, LoadSprite(normalPath));
            img.preserveAspect = true;
            Button btn = img.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = LoadSprite(hoverPath),
                pressedSprite = LoadSprite(pressedPath),
                disabledSprite = string.IsNullOrEmpty(disabledPath) ? null : LoadSprite(disabledPath)
            };
            return btn;
        }

        private static Button CreateStyledButton(string name, Transform parent, Vector2 pos, Vector2 size, Color bgColor, string text, int fontSize, Font font, out Text label)
        {
            Image img = CreateImage(name, parent, pos, size, null);
            img.color = bgColor;
            Outline outline = img.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.82f, 0.25f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            Button btn = img.gameObject.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.highlightedColor = Color.Lerp(bgColor, Color.white, 0.22f);
            colors.pressedColor = Color.Lerp(bgColor, Color.black, 0.25f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.4f, 0.65f);
            btn.colors = colors;

            label = CreateText("Label", img.transform, Vector2.zero, size - new Vector2(16f, 8f), text, fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, font);
            return btn;
        }

        private static GameObject CreateUINode(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private static Image CreateImage(string name, Transform parent, Vector2 pos, Vector2 size, Sprite sprite)
        {
            GameObject go = CreateUINode(name, parent, pos, size);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            return img;
        }

        private static Text CreateText(string name, Transform parent, Vector2 pos, Vector2 size, string content, int fontSize, FontStyle style, Color color, TextAnchor align, Font font)
        {
            GameObject go = CreateUINode(name, parent, pos, size);
            Text txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            return txt;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
        private static AudioClip LoadClip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }
}
#endif
