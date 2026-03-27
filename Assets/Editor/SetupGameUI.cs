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
    /// SampleScene with a slot-machine arcade visual theme.
    ///
    /// Run via menu: ReelWords → Setup Game UI
    /// </summary>
    public static class SetupGameUI
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        // ── Palette ───────────────────────────────────────────────────────────────
        static readonly Color ColBackground   = new Color(0.08f, 0.07f, 0.06f, 1f);   // near-black felt
        static readonly Color ColPanelDark    = new Color(0.12f, 0.10f, 0.09f, 1f);   // dark panel
        static readonly Color ColPanelMid     = new Color(0.18f, 0.15f, 0.12f, 1f);   // reel bg
        static readonly Color ColGold         = new Color(1.00f, 0.80f, 0.20f, 1f);   // gold accent
        static readonly Color ColGoldDim      = new Color(0.70f, 0.55f, 0.10f, 1f);   // dim gold border
        static readonly Color ColAmber        = new Color(1.00f, 0.65f, 0.10f, 1f);   // amber HUD
        static readonly Color ColWhite        = new Color(0.95f, 0.93f, 0.88f, 1f);   // warm white
        static readonly Color ColRed          = new Color(1.00f, 0.30f, 0.20f, 1f);   // error red-orange
        static readonly Color ColGreen        = new Color(0.15f, 0.70f, 0.30f, 1f);   // play-again green
        static readonly Color ColGreenDark    = new Color(0.08f, 0.40f, 0.18f, 1f);   // felt green
        static readonly Color ColInputBg      = new Color(0.10f, 0.08f, 0.07f, 1f);   // input background
        static readonly Color ColPlaceholder  = new Color(0.50f, 0.45f, 0.35f, 0.8f); // placeholder grey

        // ── Reel starting letters (matches Reel1–Reel6 asset sequences) ───────────
        private static readonly char[] ReelStartLetters = { 'A', 'E', 'I', 'S', 'T', 'O' };

        [MenuItem("ReelWords/Setup Game UI")]
        public static void SetupGameUIInScene()
        {
            // 1. Open SampleScene ─────────────────────────────────────────────────
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 1a. Destroy the entire old Canvas and recreate it from scratch.
            //     This guarantees no stale children survive into the new layout.
            //     Non-Canvas root GOs (GameManager, UIManager, ReelAnimator,
            //     Main Camera, EventSystem) are left untouched and re-wired below.
            GameObject oldCanvas = GameObject.Find("Canvas");
            if (oldCanvas != null)
            {
                Object.DestroyImmediate(oldCanvas);
                Debug.Log("[SetupGameUI] Destroyed old Canvas.");
            }
            GameObject oldEventSystem = GameObject.Find("EventSystem");
            if (oldEventSystem != null)
            {
                Object.DestroyImmediate(oldEventSystem);
                Debug.Log("[SetupGameUI] Destroyed old EventSystem.");
            }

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

            // 2a. Full-screen background panel ────────────────────────────────────
            GameObject bgGO = GetOrCreateChild(canvasGO, "Background");
            SetRectTransformFill(bgGO, Vector4.zero);
            Image bgImage = GetOrAddComponent<Image>(bgGO);
            bgImage.color = ColBackground;

            // 3. EventSystem ───────────────────────────────────────────────────────
            GameObject eventSystemGO = GetOrCreate("EventSystem");
            foreach (var module in eventSystemGO.GetComponents<UnityEngine.EventSystems.BaseInputModule>())
                Object.DestroyImmediate(module);
            GetOrAddComponent<UnityEngine.EventSystems.EventSystem>(eventSystemGO);
            GetOrAddComponent<InputSystemUIInputModule>(eventSystemGO);

            // 4. Header bar (top strip) ────────────────────────────────────────────
            GameObject headerGO = GetOrCreateChild(canvasGO, "Header");
            SetRectTransform(headerGO, new Vector2(0f, 1f), new Vector2(1f, 1f),
                             Vector2.zero, new Vector2(0, 80));
            RectTransform headerRT = headerGO.GetComponent<RectTransform>();
            headerRT.anchorMin = new Vector2(0, 1); headerRT.anchorMax = new Vector2(1, 1);
            headerRT.offsetMin = new Vector2(0, -80); headerRT.offsetMax = new Vector2(0, 0);
            Image headerImage = GetOrAddComponent<Image>(headerGO);
            headerImage.color = ColPanelDark;

            // Gold separator line under header
            GameObject headerLineGO = GetOrCreateChild(headerGO, "HeaderLine");
            RectTransform headerLineRT = GetOrAddComponent<RectTransform>(headerLineGO);
            headerLineRT.anchorMin = new Vector2(0, 0); headerLineRT.anchorMax = new Vector2(1, 0);
            headerLineRT.offsetMin = new Vector2(0, -2); headerLineRT.offsetMax = new Vector2(0, 0);
            Image headerLineImage = GetOrAddComponent<Image>(headerLineGO);
            headerLineImage.color = ColGoldDim;

            // Title label
            GameObject titleGO = GetOrCreateChild(headerGO, "TitleText");
            SetRectTransform(titleGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             new Vector2(0, 0), new Vector2(600, 60));
            TextMeshProUGUI titleText = GetOrAddComponent<TextMeshProUGUI>(titleGO);
            titleText.text = "REEL WORDS";
            titleText.fontSize = 42;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = ColGold;
            titleText.characterSpacing = 8;

            // 5. Score panel (top-left) ────────────────────────────────────────────
            GameObject scorePanelGO = GetOrCreateChild(canvasGO, "ScorePanel");
            SetRectTransform(scorePanelGO, new Vector2(0f, 1f), new Vector2(0f, 1f),
                             new Vector2(140, -130), new Vector2(240, 60));
            Image scorePanelImage = GetOrAddComponent<Image>(scorePanelGO);
            scorePanelImage.color = ColPanelDark;
            AddOutline(scorePanelGO, ColGoldDim);

            // Score label inside panel
            GameObject scoreLabelGO = GetOrCreateChild(scorePanelGO, "ScoreLabel");
            SetRectTransformFill(scoreLabelGO, new Vector4(8, 4, -8, -4));
            TextMeshProUGUI scoreText = GetOrAddComponent<TextMeshProUGUI>(scoreLabelGO);
            scoreText.text = "SCORE: 0";
            scoreText.fontSize = 28;
            scoreText.fontStyle = FontStyles.Bold;
            scoreText.alignment = TextAlignmentOptions.Center;
            scoreText.color = ColAmber;
            scoreText.characterSpacing = 2;

            // 6. Turns panel (top-right) ───────────────────────────────────────────
            GameObject turnsPanelGO = GetOrCreateChild(canvasGO, "TurnsPanel");
            SetRectTransform(turnsPanelGO, new Vector2(1f, 1f), new Vector2(1f, 1f),
                             new Vector2(-140, -130), new Vector2(240, 60));
            Image turnsPanelImage = GetOrAddComponent<Image>(turnsPanelGO);
            turnsPanelImage.color = ColPanelDark;
            AddOutline(turnsPanelGO, ColGoldDim);

            GameObject turnsLabelGO = GetOrCreateChild(turnsPanelGO, "TurnsLabel");
            SetRectTransformFill(turnsLabelGO, new Vector4(8, 4, -8, -4));
            TextMeshProUGUI turnsText = GetOrAddComponent<TextMeshProUGUI>(turnsLabelGO);
            turnsText.text = "TURNS: 10";
            turnsText.fontSize = 28;
            turnsText.fontStyle = FontStyles.Bold;
            turnsText.alignment = TextAlignmentOptions.Center;
            turnsText.color = ColAmber;
            turnsText.characterSpacing = 2;

            // 7. Reel cabinet panel ────────────────────────────────────────────────
            GameObject cabinetGO = GetOrCreateChild(canvasGO, "ReelCabinet");
            SetRectTransform(cabinetGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             new Vector2(0, 80), new Vector2(1020, 180));
            Image cabinetImage = GetOrAddComponent<Image>(cabinetGO);
            cabinetImage.color = ColPanelDark;
            AddOutline(cabinetGO, ColGold, 3f);

            // Inner reel row inside the cabinet
            GameObject reelRowGO = GetOrCreateChild(cabinetGO, "ReelRow");
            SetRectTransformFill(reelRowGO, new Vector4(20, 20, -20, -20));
            HorizontalLayoutGroup hlg = GetOrAddComponent<HorizontalLayoutGroup>(reelRowGO);
            hlg.spacing = 16;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.padding = new RectOffset(8, 8, 8, 8);

            var reelLabelObjects    = new TextMeshProUGUI[6];
            var outgoingLabelObjects = new TextMeshProUGUI[6];
            var incomingLabelObjects = new TextMeshProUGUI[6];
            var slotRectObjects      = new RectTransform[6];

            for (int i = 0; i < 6; i++)
            {
                // Outer frame (gold border around each slot)
                string frameName = $"Reel{i + 1}Frame";
                GameObject frameGO = GetOrCreateChild(reelRowGO, frameName);
                SetRectTransform(frameGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                 Vector2.zero, new Vector2(140, 120));
                Image frameImage = GetOrAddComponent<Image>(frameGO);
                frameImage.color = ColGoldDim;

                // Inner slot (RectMask2D clip container)
                string slotName = $"Reel{i + 1}Slot";
                GameObject slotGO = GetOrCreateChild(frameGO, slotName);
                SetRectTransformFill(slotGO, new Vector4(3, 3, -3, -3));
                GetOrAddComponent<RectMask2D>(slotGO);
                Image slotImage = GetOrAddComponent<Image>(slotGO);
                slotImage.color = ColPanelMid;

                slotRectObjects[i] = slotGO.GetComponent<RectTransform>();

                // Slot highlight bar (subtle horizontal line at centre)
                GameObject highlightGO = GetOrCreateChild(slotGO, "Highlight");
                RectTransform hlRT = GetOrAddComponent<RectTransform>(highlightGO);
                hlRT.anchorMin = new Vector2(0, 0.5f); hlRT.anchorMax = new Vector2(1, 0.5f);
                hlRT.offsetMin = new Vector2(0, -1); hlRT.offsetMax = new Vector2(0, 1);
                Image hlImage = GetOrAddComponent<Image>(highlightGO);
                hlImage.color = new Color(1f, 0.8f, 0.2f, 0.15f);

                // OutgoingLabel
                GameObject outGO = GetOrCreateChild(slotGO, "OutgoingLabel");
                SetRectTransformFill(outGO, new Vector4(0, 2, 0, -2));
                TextMeshProUGUI outTMP = GetOrAddComponent<TextMeshProUGUI>(outGO);
                outTMP.text = ReelStartLetters[i].ToString().ToUpper();
                outTMP.fontSize = 64;
                outTMP.fontStyle = FontStyles.Bold;
                outTMP.alignment = TextAlignmentOptions.Center;
                outTMP.color = ColWhite;

                // IncomingLabel (starts below the clip window — slot height = ~114px after padding)
                GameObject inGO = GetOrCreateChild(slotGO, "IncomingLabel");
                SetRectTransform(inGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                 new Vector2(0, -114), new Vector2(134, 114));
                TextMeshProUGUI inTMP = GetOrAddComponent<TextMeshProUGUI>(inGO);
                inTMP.text = "";
                inTMP.fontSize = 64;
                inTMP.fontStyle = FontStyles.Bold;
                inTMP.alignment = TextAlignmentOptions.Center;
                inTMP.color = ColGold;  // incoming letter appears in gold during animation

                reelLabelObjects[i]     = outTMP;
                outgoingLabelObjects[i] = outTMP;
                incomingLabelObjects[i] = inTMP;
            }

            // 8. Input area ────────────────────────────────────────────────────────
            GameObject inputAreaGO = GetOrCreateChild(canvasGO, "InputArea");
            SetRectTransform(inputAreaGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             new Vector2(0, -80), new Vector2(800, 80));
            Image inputAreaImage = GetOrAddComponent<Image>(inputAreaGO);
            inputAreaImage.color = ColPanelDark;
            AddOutline(inputAreaGO, ColGoldDim, 2f);

            GameObject inputGO = GetOrCreateChild(inputAreaGO, "InputField");
            SetRectTransformFill(inputGO, new Vector4(6, 6, -6, -6));
            Image inputImage = GetOrAddComponent<Image>(inputGO);
            inputImage.color = ColInputBg;

            TMP_InputField inputField = GetOrAddComponent<TMP_InputField>(inputGO);
            inputField.lineType = TMP_InputField.LineType.SingleLine;

            GameObject textAreaGO = GetOrCreateChild(inputGO, "Text Area");
            SetRectTransformFill(textAreaGO, new Vector4(14, 6, -14, -7));
            GetOrAddComponent<RectMask2D>(textAreaGO);

            GameObject placeholderGO = GetOrCreateChild(textAreaGO, "Placeholder");
            SetRectTransformFill(placeholderGO, Vector4.zero);
            TextMeshProUGUI placeholder = GetOrAddComponent<TextMeshProUGUI>(placeholderGO);
            placeholder.text = "TYPE A WORD…";
            placeholder.fontSize = 30;
            placeholder.fontStyle = FontStyles.Italic;
            placeholder.color = ColPlaceholder;
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            placeholder.characterSpacing = 3;

            GameObject inputTextGO = GetOrCreateChild(textAreaGO, "Text");
            SetRectTransformFill(inputTextGO, Vector4.zero);
            TextMeshProUGUI inputText = GetOrAddComponent<TextMeshProUGUI>(inputTextGO);
            inputText.text = "";
            inputText.fontSize = 30;
            inputText.fontStyle = FontStyles.Bold;
            inputText.color = ColGold;
            inputText.alignment = TextAlignmentOptions.MidlineLeft;
            inputText.characterSpacing = 3;

            using (var so = new SerializedObject(inputField))
            {
                so.FindProperty("m_TextViewport").objectReferenceValue = textAreaGO.GetComponent<RectTransform>();
                so.FindProperty("m_TextComponent").objectReferenceValue = inputText;
                so.FindProperty("m_Placeholder").objectReferenceValue = placeholder;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 9. Error text ────────────────────────────────────────────────────────
            GameObject errorGO = GetOrCreateChild(canvasGO, "ErrorText");
            SetRectTransform(errorGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             new Vector2(0, -155), new Vector2(800, 40));
            TextMeshProUGUI errorText = GetOrAddComponent<TextMeshProUGUI>(errorGO);
            errorText.text = "";
            errorText.fontSize = 26;
            errorText.fontStyle = FontStyles.Bold;
            errorText.color = ColRed;
            errorText.alignment = TextAlignmentOptions.Center;
            errorText.characterSpacing = 2;

            // 9b. Hint button (right of input area) ───────────────────────────────
            GameObject hintButtonGO = GetOrCreateChild(canvasGO, "HintButton");
            SetRectTransform(hintButtonGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             new Vector2(490, -80), new Vector2(130, 80));
            Image hintButtonImage = GetOrAddComponent<Image>(hintButtonGO);
            hintButtonImage.color = new Color(0.45f, 0.32f, 0.08f, 1f);  // dark amber
            Button hintButton = GetOrAddComponent<Button>(hintButtonGO);
            AddOutline(hintButtonGO, ColGoldDim);

            GameObject hintButtonTextGO = GetOrCreateChild(hintButtonGO, "HintButtonText");
            SetRectTransformFill(hintButtonTextGO, Vector4.zero);
            TextMeshProUGUI hintButtonText = GetOrAddComponent<TextMeshProUGUI>(hintButtonTextGO);
            hintButtonText.text = "HINT";
            hintButtonText.fontSize = 24;
            hintButtonText.fontStyle = FontStyles.Bold;
            hintButtonText.alignment = TextAlignmentOptions.Center;
            hintButtonText.color = ColGold;
            hintButtonText.characterSpacing = 3;

            // 9c. Hint text display (below error text) ────────────────────────────
            GameObject hintTextGO = GetOrCreateChild(canvasGO, "HintText");
            SetRectTransform(hintTextGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             new Vector2(0, -205), new Vector2(800, 40));
            TextMeshProUGUI hintText = GetOrAddComponent<TextMeshProUGUI>(hintTextGO);
            hintText.text = "";
            hintText.fontSize = 26;
            hintText.fontStyle = FontStyles.Italic;
            hintText.color = ColGold;
            hintText.alignment = TextAlignmentOptions.Center;

            // 10. GameManager + UIManager GameObjects ──────────────────────────────
            GameObject gmGO = GetOrCreate("GameManager");
            GameManager gameManager = GetOrAddComponent<GameManager>(gmGO);
            GameObject uimGO = GetOrCreate("UIManager");
            UIManager uiManager = GetOrAddComponent<UIManager>(uimGO);

            // 11. Game-over panel ──────────────────────────────────────────────────
            GameObject gameOverPanelGO = GetOrCreateChild(canvasGO, "GameOverPanel");
            SetRectTransform(gameOverPanelGO,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 0), new Vector2(700, 420));
            Image gameOverImage = GetOrAddComponent<Image>(gameOverPanelGO);
            gameOverImage.color = ColGreenDark;
            AddOutline(gameOverPanelGO, ColGold, 3f);
            gameOverPanelGO.SetActive(false);

            // "GAME OVER" heading
            GameObject gameOverHeadingGO = GetOrCreateChild(gameOverPanelGO, "GameOverHeading");
            SetRectTransform(gameOverHeadingGO, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                             new Vector2(0, -50), new Vector2(640, 60));
            TextMeshProUGUI gameOverHeading = GetOrAddComponent<TextMeshProUGUI>(gameOverHeadingGO);
            gameOverHeading.text = "GAME OVER";
            gameOverHeading.fontSize = 52;
            gameOverHeading.fontStyle = FontStyles.Bold;
            gameOverHeading.alignment = TextAlignmentOptions.Center;
            gameOverHeading.color = ColGold;
            gameOverHeading.characterSpacing = 8;

            // Gold separator
            GameObject goLineGO = GetOrCreateChild(gameOverPanelGO, "Separator");
            SetRectTransform(goLineGO, new Vector2(0.1f, 1f), new Vector2(0.9f, 1f),
                             new Vector2(0, -95), new Vector2(0, 2));
            RectTransform goLineRT = goLineGO.GetComponent<RectTransform>();
            goLineRT.anchorMin = new Vector2(0.1f, 1f); goLineRT.anchorMax = new Vector2(0.9f, 1f);
            goLineRT.offsetMin = new Vector2(0, -97); goLineRT.offsetMax = new Vector2(0, -95);
            Image goLineImage = GetOrAddComponent<Image>(goLineGO);
            goLineImage.color = ColGoldDim;

            // FinalScoreText
            GameObject finalScoreGO = GetOrCreateChild(gameOverPanelGO, "FinalScoreText");
            SetRectTransform(finalScoreGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             new Vector2(0, 60), new Vector2(600, 70));
            TextMeshProUGUI finalScoreText = GetOrAddComponent<TextMeshProUGUI>(finalScoreGO);
            finalScoreText.text = "SCORE: 0";
            finalScoreText.fontSize = 52;
            finalScoreText.fontStyle = FontStyles.Bold;
            finalScoreText.alignment = TextAlignmentOptions.Center;
            finalScoreText.color = ColWhite;
            finalScoreText.characterSpacing = 4;

            // HighScoreText
            GameObject highScoreGO = GetOrCreateChild(gameOverPanelGO, "HighScoreText");
            SetRectTransform(highScoreGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             new Vector2(0, -10), new Vector2(600, 50));
            TextMeshProUGUI highScoreText = GetOrAddComponent<TextMeshProUGUI>(highScoreGO);
            highScoreText.text = "HIGH SCORE: 0";
            highScoreText.fontSize = 34;
            highScoreText.fontStyle = FontStyles.Bold;
            highScoreText.alignment = TextAlignmentOptions.Center;
            highScoreText.color = ColGold;
            highScoreText.characterSpacing = 2;

            // PlayAgainButton
            GameObject playAgainGO = GetOrCreateChild(gameOverPanelGO, "PlayAgainButton");
            SetRectTransform(playAgainGO, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                             new Vector2(0, 70), new Vector2(320, 64));
            Image playAgainImage = GetOrAddComponent<Image>(playAgainGO);
            playAgainImage.color = ColGreen;
            Button playAgainButton = GetOrAddComponent<Button>(playAgainGO);
            AddOutline(playAgainGO, new Color(0.1f, 0.5f, 0.2f, 1f));

            GameObject buttonTextGO = GetOrCreateChild(playAgainGO, "ButtonText");
            SetRectTransformFill(buttonTextGO, Vector4.zero);
            TextMeshProUGUI buttonText = GetOrAddComponent<TextMeshProUGUI>(buttonTextGO);
            buttonText.text = "PLAY AGAIN";
            buttonText.fontSize = 30;
            buttonText.fontStyle = FontStyles.Bold;
            buttonText.alignment = TextAlignmentOptions.Center;
            buttonText.color = ColWhite;
            buttonText.characterSpacing = 4;

            // 12. Timer display — centred below the header bar ────────────────────
            GameObject timerTextGO = GetOrCreateChild(canvasGO, "TimerText");
            SetRectTransform(timerTextGO, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                             new Vector2(0, -110), new Vector2(160, 52));
            TextMeshProUGUI timerText = GetOrAddComponent<TextMeshProUGUI>(timerTextGO);
            timerText.text = "30";
            timerText.fontSize = 44;
            timerText.fontStyle = FontStyles.Bold;
            timerText.alignment = TextAlignmentOptions.Center;
            timerText.color = ColAmber;
            timerTextGO.SetActive(false);

            // 13. Timer toggle (bottom-left) ───────────────────────────────────────
            GameObject timerToggleGO = GetOrCreateChild(canvasGO, "TimerToggle");
            SetRectTransform(timerToggleGO, new Vector2(0f, 0f), new Vector2(0f, 0f),
                             new Vector2(110, 36), new Vector2(180, 36));
            Toggle timerToggle = GetOrAddComponent<Toggle>(timerToggleGO);

            GameObject toggleBgGO = GetOrCreateChild(timerToggleGO, "Background");
            SetRectTransform(toggleBgGO, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                             new Vector2(12, 0), new Vector2(22, 22));
            Image toggleBgImage = GetOrAddComponent<Image>(toggleBgGO);
            toggleBgImage.color = new Color(0.3f, 0.25f, 0.2f, 1f);

            GameObject toggleCheckGO = GetOrCreateChild(toggleBgGO, "Checkmark");
            SetRectTransform(toggleCheckGO, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             Vector2.zero, new Vector2(18, 18));
            Image toggleCheckImage = GetOrAddComponent<Image>(toggleCheckGO);
            toggleCheckImage.color = ColAmber;

            timerToggle.targetGraphic = toggleBgImage;
            timerToggle.graphic = toggleCheckImage;

            GameObject toggleLabelGO = GetOrCreateChild(timerToggleGO, "ToggleLabel");
            SetRectTransformFill(toggleLabelGO, new Vector4(32, 0, 0, 0));
            TextMeshProUGUI toggleLabel = GetOrAddComponent<TextMeshProUGUI>(toggleLabelGO);
            toggleLabel.text = "TIMER";
            toggleLabel.fontSize = 22;
            toggleLabel.fontStyle = FontStyles.Bold;
            toggleLabel.color = new Color(0.6f, 0.55f, 0.45f, 1f);
            toggleLabel.alignment = TextAlignmentOptions.MidlineLeft;
            toggleLabel.characterSpacing = 2;

            // 14. Wire UIManager ───────────────────────────────────────────────────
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
                so.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanelGO;
                so.FindProperty("finalScoreText").objectReferenceValue = finalScoreText;
                so.FindProperty("highScoreText").objectReferenceValue = highScoreText;
                so.FindProperty("playAgainButton").objectReferenceValue = playAgainButton;
                so.FindProperty("timerText").objectReferenceValue = timerText;
                so.FindProperty("timerToggle").objectReferenceValue = timerToggle;
                so.FindProperty("hintButton").objectReferenceValue = hintButton;
                so.FindProperty("hintText").objectReferenceValue = hintText;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 15. ReelAnimator ─────────────────────────────────────────────────────
            GameObject reelAnimGO = GetOrCreate("ReelAnimator");
            ReelAnimator reelAnimator = GetOrAddComponent<ReelAnimator>(reelAnimGO);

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

            using (var so = new SerializedObject(uiManager))
            {
                so.FindProperty("reelAnimator").objectReferenceValue = reelAnimator;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 16. Wire GameManager ─────────────────────────────────────────────────
            using (var so = new SerializedObject(gameManager))
            {
                so.FindProperty("uiManager").objectReferenceValue = uiManager;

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

                var scoring = AssetDatabase.LoadAssetAtPath<LetterScoring>("Assets/Data/Scoring/LetterScoring.asset");
                so.FindProperty("scoring").objectReferenceValue = scoring;

                GameObject mainCam = GameObject.Find("Main Camera");
                WordValidator wv = mainCam != null ? mainCam.GetComponent<WordValidator>() : null;
                if (wv == null) Debug.LogWarning("[SetupGameUI] WordValidator not found on Main Camera.");
                so.FindProperty("validator").objectReferenceValue = wv;

                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 17. Update UIManager display methods to use new label format ─────────
            // (Score/Turns now display as "SCORE: N" / "TURNS: N" — handled in UIManager)

            // 18. Save ─────────────────────────────────────────────────────────────
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[SetupGameUI] SampleScene rebuilt with arcade theme and saved.");
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private static GameObject GetOrCreate(string name)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? go : new GameObject(name);
        }

        private static GameObject GetOrCreateChild(GameObject parent, string name)
        {
            Transform existing = parent.transform.Find(name);
            GameObject child;
            if (existing != null)
            {
                child = existing.gameObject;
            }
            else
            {
                child = new GameObject(name);
                child.transform.SetParent(parent.transform, false);
            }
            // Ensure RectTransform exists — required for all uGUI children.
            if (child.GetComponent<RectTransform>() == null)
                child.AddComponent<RectTransform>();
            return child;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            if (c == null) c = go.AddComponent<T>();
            return c;
        }

        private static void SetRectTransform(GameObject go,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;
        }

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

        /// <summary>
        /// Adds a thin Outline component to simulate a border.
        /// Unity UI doesn't have a border primitive, so we use a slightly larger
        /// Image sibling behind the target — simpler and more controllable than Outline.
        /// This version uses an Outline effect on the Image itself for subtlety.
        /// </summary>
        private static void AddOutline(GameObject go, Color colour, float width = 1.5f)
        {
            // Remove any existing Outline to avoid duplicates
            var existing = go.GetComponent<Outline>();
            if (existing != null) Object.DestroyImmediate(existing);

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = colour;
            outline.effectDistance = new Vector2(width, -width);
        }
    }
}
