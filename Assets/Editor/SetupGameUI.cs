using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;
using TMPro;
using ReelWords.Data;
using ReelWords.UI;
using ReelWords.Validation;

namespace ReelWords.Editor
{
    /// <summary>
    /// Idempotent editor utility that builds the full uGUI Canvas hierarchy in
    /// SampleScene, wires all serialised fields on UIManager and GameManager, and
    /// saves the scene.
    ///
    /// Run via menu: ReelWords → Setup Game UI
    /// Or via batch mode:
    ///   unity -batchmode -quit -projectPath "$PROJECT" -executeMethod ReelWords.Editor.SetupGameUI.SetupGameUIInScene
    ///
    /// Idempotency: existing Canvas/EventSystem/GameManager/UIManager GameObjects are
    /// detected and reused rather than duplicated.
    /// </summary>
    public static class SetupGameUI
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        // ── Reel starting letters (matches Reel1–Reel6 asset sequences) ───────────
        private static readonly char[] ReelStartLetters = { 'A', 'B', 'H', 'V', 'L', 'F' };

        [MenuItem("ReelWords/Setup Game UI")]
        public static void SetupGameUIInScene()
        {
            // 1. Open SampleScene ─────────────────────────────────────────────────
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 2. Canvas ───────────────────────────────────────────────────────────
            GameObject canvasGO = GetOrCreate("Canvas");
            Canvas canvas = GetOrAddComponent<Canvas>(canvasGO);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            CanvasScaler scaler = GetOrAddComponent<CanvasScaler>(canvasGO);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GetOrAddComponent<GraphicRaycaster>(canvasGO);

            // 3. EventSystem — replace legacy BaseInputModule components with InputSystemUIInputModule
            GameObject eventSystemGO = GetOrCreate("EventSystem");
            // Remove any existing BaseInputModule subclasses (e.g. legacy StandaloneInputModule)
            // that are incompatible with the new Input System.
            foreach (var module in eventSystemGO.GetComponents<UnityEngine.EventSystems.BaseInputModule>())
                Object.DestroyImmediate(module);

            GetOrAddComponent<UnityEngine.EventSystems.EventSystem>(eventSystemGO);
            GetOrAddComponent<InputSystemUIInputModule>(eventSystemGO);

            // 4. ReelRow — HorizontalLayoutGroup with 6 reel labels ─────────────
            GameObject reelRowGO = GetOrCreateChild(canvasGO, "ReelRow");
            SetRectTransform(reelRowGO, new Vector2(0.5f, 0.8f), new Vector2(0.5f, 0.8f),
                             new Vector2(0, 0), new Vector2(900, 80));

            HorizontalLayoutGroup hlg = GetOrAddComponent<HorizontalLayoutGroup>(reelRowGO);
            hlg.spacing = 20;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Ensure Image background for LayoutGroup (optional, helps resize)
            // Not required — just leave plain.

            var reelLabelObjects   = new TextMeshProUGUI[6];  // OutgoingLabel per reel
            var outgoingLabelObjects = new TextMeshProUGUI[6];
            var incomingLabelObjects = new TextMeshProUGUI[6];
            var slotRectObjects      = new RectTransform[6];

            for (int i = 0; i < 6; i++)
            {
                // ── Reel{N}Slot — RectMask2D clip container ─────────────────────
                string slotName = $"Reel{i + 1}Slot";
                GameObject slotGO = GetOrCreateChild(reelRowGO, slotName);
                SetRectTransform(slotGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                 new Vector2(0, 0), new Vector2(120, 80));
                GetOrAddComponent<RectMask2D>(slotGO);

                // Transparent Image required for RectMask2D to clip children correctly.
                Image slotImage = GetOrAddComponent<Image>(slotGO);
                slotImage.color = new Color(0, 0, 0, 0);

                slotRectObjects[i] = slotGO.GetComponent<RectTransform>();

                // ── OutgoingLabel — primary visible letter ──────────────────────
                GameObject outGO = GetOrCreateChild(slotGO, "OutgoingLabel");
                SetRectTransform(outGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                 new Vector2(0, 0), new Vector2(120, 80));
                TextMeshProUGUI outTMP = GetOrAddComponent<TextMeshProUGUI>(outGO);
                outTMP.text = ReelStartLetters[i].ToString().ToUpper();
                outTMP.fontSize = 48;
                outTMP.alignment = TextAlignmentOptions.Center;
                outTMP.color = Color.white;

                // ── IncomingLabel — next letter, starts below the clip window ───
                GameObject inGO = GetOrCreateChild(slotGO, "IncomingLabel");
                SetRectTransform(inGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                 new Vector2(0, -80), new Vector2(120, 80));
                TextMeshProUGUI inTMP = GetOrAddComponent<TextMeshProUGUI>(inGO);
                inTMP.text = "";
                inTMP.fontSize = 48;
                inTMP.alignment = TextAlignmentOptions.Center;
                inTMP.color = Color.white;

                reelLabelObjects[i]    = outTMP;   // used by UIManager.reelLabels
                outgoingLabelObjects[i] = outTMP;
                incomingLabelObjects[i] = inTMP;
            }

            // 5. InputField (TMP_InputField) ───────────────────────────────────────
            GameObject inputGO = GetOrCreateChild(canvasGO, "InputField");
            SetRectTransform(inputGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             new Vector2(0, 0), new Vector2(600, 60));

            // TMP_InputField requires Image + TMP_InputField on the root, plus a
            // Text Area child with a TextMeshProUGUI for the actual text and one for placeholder.
            Image inputImage = GetOrAddComponent<Image>(inputGO);
            inputImage.color = new Color(0.15f, 0.15f, 0.15f, 1f);

            TMP_InputField inputField = GetOrAddComponent<TMP_InputField>(inputGO);
            inputField.lineType = TMP_InputField.LineType.SingleLine;

            // Text Area child
            GameObject textAreaGO = GetOrCreateChild(inputGO, "Text Area");
            SetRectTransformFill(textAreaGO, new Vector4(10, 6, -10, -7));
            RectMask2D mask = GetOrAddComponent<RectMask2D>(textAreaGO);

            // Placeholder child of Text Area
            GameObject placeholderGO = GetOrCreateChild(textAreaGO, "Placeholder");
            SetRectTransformFill(placeholderGO, Vector4.zero);
            TextMeshProUGUI placeholder = GetOrAddComponent<TextMeshProUGUI>(placeholderGO);
            placeholder.text = "Type a word...";
            placeholder.fontSize = 28;
            placeholder.fontStyle = FontStyles.Italic;
            placeholder.color = new Color(0.7f, 0.7f, 0.7f, 0.8f);
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;

            // Input Text child of Text Area
            GameObject inputTextGO = GetOrCreateChild(textAreaGO, "Text");
            SetRectTransformFill(inputTextGO, Vector4.zero);
            TextMeshProUGUI inputText = GetOrAddComponent<TextMeshProUGUI>(inputTextGO);
            inputText.text = "";
            inputText.fontSize = 28;
            inputText.color = Color.white;
            inputText.alignment = TextAlignmentOptions.MidlineLeft;

            // Wire TMP_InputField's internal references via SerializedObject
            using (var so = new SerializedObject(inputField))
            {
                so.FindProperty("m_TextViewport").objectReferenceValue =
                    textAreaGO.GetComponent<RectTransform>();
                so.FindProperty("m_TextComponent").objectReferenceValue = inputText;
                so.FindProperty("m_Placeholder").objectReferenceValue = placeholder;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 6. ScoreText ─────────────────────────────────────────────────────────
            GameObject scoreGO = GetOrCreateChild(canvasGO, "ScoreText");
            SetRectTransform(scoreGO, new Vector2(0f, 1f), new Vector2(0f, 1f),
                             new Vector2(160, -40), new Vector2(300, 50));
            TextMeshProUGUI scoreText = GetOrAddComponent<TextMeshProUGUI>(scoreGO);
            scoreText.text = "Score: 0";
            scoreText.fontSize = 32;
            scoreText.color = Color.white;

            // 7. TurnsText ─────────────────────────────────────────────────────────
            GameObject turnsGO = GetOrCreateChild(canvasGO, "TurnsText");
            SetRectTransform(turnsGO, new Vector2(1f, 1f), new Vector2(1f, 1f),
                             new Vector2(-160, -40), new Vector2(300, 50));
            TextMeshProUGUI turnsText = GetOrAddComponent<TextMeshProUGUI>(turnsGO);
            turnsText.text = "Turns: 10";
            turnsText.fontSize = 32;
            turnsText.color = Color.white;

            // 8. ErrorText ─────────────────────────────────────────────────────────
            GameObject errorGO = GetOrCreateChild(canvasGO, "ErrorText");
            SetRectTransform(errorGO, new Vector2(0.5f, 0.35f), new Vector2(0.5f, 0.35f),
                             new Vector2(0, 0), new Vector2(700, 50));
            TextMeshProUGUI errorText = GetOrAddComponent<TextMeshProUGUI>(errorGO);
            errorText.text = "";
            errorText.fontSize = 28;
            errorText.color = Color.red;
            errorText.alignment = TextAlignmentOptions.Center;

            // 9. GameManager GameObject ────────────────────────────────────────────
            GameObject gmGO = GetOrCreate("GameManager");
            GameManager gameManager = GetOrAddComponent<GameManager>(gmGO);

            // 10. UIManager GameObject ─────────────────────────────────────────────
            GameObject uimGO = GetOrCreate("UIManager");
            UIManager uiManager = GetOrAddComponent<UIManager>(uimGO);

            // 10a. GameOverPanel hierarchy ─────────────────────────────────────────
            GameObject gameOverPanelGO = GetOrCreateChild(canvasGO, "GameOverPanel");
            SetRectTransform(gameOverPanelGO,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 0), new Vector2(800, 400));
            Image gameOverImage = GetOrAddComponent<Image>(gameOverPanelGO);
            gameOverImage.color = new Color(0f, 0f, 0f, 0.85f);
            gameOverPanelGO.SetActive(false);
            Debug.Log("[SetupGameUI] GameOverPanel created");

            // FinalScoreText child
            GameObject finalScoreGO = GetOrCreateChild(gameOverPanelGO, "FinalScoreText");
            SetRectTransform(finalScoreGO,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 100), new Vector2(700, 60));
            TextMeshProUGUI finalScoreText = GetOrAddComponent<TextMeshProUGUI>(finalScoreGO);
            finalScoreText.text = "Score: 0";
            finalScoreText.fontSize = 48;
            finalScoreText.alignment = TextAlignmentOptions.Center;
            finalScoreText.color = Color.white;

            // HighScoreText child
            GameObject highScoreGO = GetOrCreateChild(gameOverPanelGO, "HighScoreText");
            SetRectTransform(highScoreGO,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 20), new Vector2(700, 50));
            TextMeshProUGUI highScoreText = GetOrAddComponent<TextMeshProUGUI>(highScoreGO);
            highScoreText.text = "High Score: 0";
            highScoreText.fontSize = 36;
            highScoreText.alignment = TextAlignmentOptions.Center;
            highScoreText.color = new Color(1f, 0.85f, 0f, 1f);  // gold

            // PlayAgainButton child
            GameObject playAgainGO = GetOrCreateChild(gameOverPanelGO, "PlayAgainButton");
            SetRectTransform(playAgainGO,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, -80), new Vector2(300, 60));
            Image playAgainImage = GetOrAddComponent<Image>(playAgainGO);
            playAgainImage.color = new Color(0.2f, 0.8f, 0.2f, 1f);  // green
            Button playAgainButton = GetOrAddComponent<Button>(playAgainGO);

            // ButtonText child of PlayAgainButton
            GameObject buttonTextGO = GetOrCreateChild(playAgainGO, "ButtonText");
            SetRectTransform(buttonTextGO,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 0), new Vector2(280, 50));
            TextMeshProUGUI buttonText = GetOrAddComponent<TextMeshProUGUI>(buttonTextGO);
            buttonText.text = "Play Again";
            buttonText.fontSize = 32;
            buttonText.alignment = TextAlignmentOptions.Center;
            buttonText.color = Color.white;
            Debug.Log("[SetupGameUI] PlayAgainButton created");

            // 10b. TimerText (HUD, top-center) ────────────────────────────────────
            GameObject timerTextGO = GetOrCreateChild(canvasGO, "TimerText");
            SetRectTransform(timerTextGO,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -40), new Vector2(200, 60));
            TextMeshProUGUI timerText = GetOrAddComponent<TextMeshProUGUI>(timerTextGO);
            timerText.text = "30";
            timerText.fontSize = 40;
            timerText.alignment = TextAlignmentOptions.Center;
            timerText.color = Color.white;
            timerTextGO.SetActive(false);  // hidden until timer mode enabled
            Debug.Log("[SetupGameUI] TimerText created");

            // 10c. TimerToggle (bottom-left) ──────────────────────────────────────
            GameObject timerToggleGO = GetOrCreateChild(canvasGO, "TimerToggle");
            SetRectTransform(timerToggleGO,
                new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(120, 40), new Vector2(200, 40));
            Toggle timerToggle = GetOrAddComponent<Toggle>(timerToggleGO);

            // Background child (required for Unity Toggle structure)
            GameObject toggleBgGO = GetOrCreateChild(timerToggleGO, "Background");
            SetRectTransform(toggleBgGO,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(10, 0), new Vector2(20, 20));
            Image toggleBgImage = GetOrAddComponent<Image>(toggleBgGO);
            toggleBgImage.color = Color.white;

            // Checkmark child of Background
            GameObject toggleCheckGO = GetOrCreateChild(toggleBgGO, "Checkmark");
            SetRectTransform(toggleCheckGO,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 0), new Vector2(20, 20));
            Image toggleCheckImage = GetOrAddComponent<Image>(toggleCheckGO);
            toggleCheckImage.color = new Color(0.2f, 0.8f, 0.2f, 1f);  // green

            // Wire Toggle's targetGraphic and graphic directly on the component
            timerToggle.targetGraphic = toggleBgImage;
            timerToggle.graphic = toggleCheckImage;

            // ToggleLabel child of TimerToggle
            GameObject toggleLabelGO = GetOrCreateChild(timerToggleGO, "ToggleLabel");
            SetRectTransformFill(toggleLabelGO, new Vector4(30, 0, 0, 0));
            TextMeshProUGUI toggleLabel = GetOrAddComponent<TextMeshProUGUI>(toggleLabelGO);
            toggleLabel.text = "Timer";
            toggleLabel.fontSize = 24;
            toggleLabel.color = Color.white;
            toggleLabel.alignment = TextAlignmentOptions.MidlineLeft;
            Debug.Log("[SetupGameUI] TimerToggle created");

            // 11. Wire UIManager fields via SerializedObject ───────────────────────
            using (var so = new SerializedObject(uiManager))
            {
                so.FindProperty("gameManager").objectReferenceValue = gameManager;
                so.FindProperty("inputField").objectReferenceValue = inputField;

                SerializedProperty reelLabelsProp = so.FindProperty("reelLabels");
                reelLabelsProp.arraySize = 6;
                for (int i = 0; i < 6; i++)
                    reelLabelsProp.GetArrayElementAtIndex(i).objectReferenceValue = reelLabelObjects[i];

                so.FindProperty("scoreText").objectReferenceValue = scoreText;
                so.FindProperty("turnsText").objectReferenceValue = turnsText;
                so.FindProperty("errorText").objectReferenceValue = errorText;

                // New S04 fields: game-over panel and timer UI
                so.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanelGO;
                so.FindProperty("finalScoreText").objectReferenceValue = finalScoreText;
                so.FindProperty("highScoreText").objectReferenceValue = highScoreText;
                so.FindProperty("playAgainButton").objectReferenceValue = playAgainButton;
                so.FindProperty("timerText").objectReferenceValue = timerText;
                so.FindProperty("timerToggle").objectReferenceValue = timerToggle;

                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 11b. ReelAnimator GameObject ─────────────────────────────────────────
            GameObject reelAnimGO = GetOrCreate("ReelAnimator");
            ReelAnimator reelAnimator = GetOrAddComponent<ReelAnimator>(reelAnimGO);

            // Wire ReelAnimator serialised fields (outgoingLabels, incomingLabels, slotRects).
            using (var so = new SerializedObject(reelAnimator))
            {
                SerializedProperty outProp = so.FindProperty("outgoingLabels");
                outProp.arraySize = 6;
                for (int i = 0; i < 6; i++)
                    outProp.GetArrayElementAtIndex(i).objectReferenceValue = outgoingLabelObjects[i];

                SerializedProperty inProp = so.FindProperty("incomingLabels");
                inProp.arraySize = 6;
                for (int i = 0; i < 6; i++)
                    inProp.GetArrayElementAtIndex(i).objectReferenceValue = incomingLabelObjects[i];

                SerializedProperty slotProp = so.FindProperty("slotRects");
                slotProp.arraySize = 6;
                for (int i = 0; i < 6; i++)
                    slotProp.GetArrayElementAtIndex(i).objectReferenceValue = slotRectObjects[i];

                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Wire UIManager.reelAnimator to the ReelAnimator component.
            using (var so = new SerializedObject(uiManager))
            {
                so.FindProperty("reelAnimator").objectReferenceValue = reelAnimator;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 12. Wire GameManager fields via SerializedObject ─────────────────────
            using (var so = new SerializedObject(gameManager))
            {
                // UIManager reference
                so.FindProperty("uiManager").objectReferenceValue = uiManager;

                // Reel assets
                SerializedProperty reelsProp = so.FindProperty("reels");
                reelsProp.arraySize = 6;
                for (int i = 1; i <= 6; i++)
                {
                    string assetPath = $"Assets/Data/Reels/Reel{i}.asset";
                    var reelData = AssetDatabase.LoadAssetAtPath<ReelData>(assetPath);
                    if (reelData == null)
                        Debug.LogWarning($"[SetupGameUI] ReelData not found at {assetPath}");
                    reelsProp.GetArrayElementAtIndex(i - 1).objectReferenceValue = reelData;
                }

                // LetterScoring asset
                var scoring = AssetDatabase.LoadAssetAtPath<LetterScoring>("Assets/Data/Scoring/LetterScoring.asset");
                if (scoring == null)
                    Debug.LogWarning("[SetupGameUI] LetterScoring asset not found at Assets/Data/Scoring/LetterScoring.asset");
                so.FindProperty("scoring").objectReferenceValue = scoring;

                // WordValidator — lives on Main Camera
                GameObject mainCam = GameObject.Find("Main Camera");
                WordValidator wv = mainCam != null ? mainCam.GetComponent<WordValidator>() : null;
                if (wv == null)
                    Debug.LogWarning("[SetupGameUI] WordValidator not found on Main Camera — wire manually.");
                so.FindProperty("validator").objectReferenceValue = wv;

                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 13. Mark dirty and save ──────────────────────────────────────────────
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[SetupGameUI] SampleScene wired and saved: {ScenePath}");
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        /// <summary>Finds a root-level GameObject by name, or creates a new one.</summary>
        private static GameObject GetOrCreate(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null)
                go = new GameObject(name);
            return go;
        }

        /// <summary>Finds a named child of parent, or creates a new child.</summary>
        private static GameObject GetOrCreateChild(GameObject parent, string name)
        {
            Transform existing = parent.transform.Find(name);
            if (existing != null)
                return existing.gameObject;

            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child;
        }

        /// <summary>Gets existing component or adds a new one.</summary>
        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            if (c == null)
                c = go.AddComponent<T>();
            return c;
        }

        /// <summary>
        /// Sets RectTransform anchors (min = max = anchor), pivot = anchor,
        /// anchoredPosition, and sizeDelta.
        /// </summary>
        private static void SetRectTransform(
            GameObject go,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;
        }

        /// <summary>
        /// Sets a RectTransform to stretch-fill its parent.
        /// <paramref name="offsets"/> = (left, bottom, right, top) padding.
        /// </summary>
        private static void SetRectTransformFill(GameObject go, Vector4 offsets)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(offsets.x, offsets.y);
            rt.offsetMax = new Vector2(offsets.z, offsets.w);
        }
    }
}
