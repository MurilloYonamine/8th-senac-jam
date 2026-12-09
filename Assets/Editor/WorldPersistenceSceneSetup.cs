/*
 * Autor: Murillo Gomes Yonamine
 * Data: 10/12/2026
 * Descrição: Configura IDs persistentes da cena e valida o menu de pausa.
 */
using System;
using System.Collections.Generic;
using SenacJam.Core.Services.Save;
using SenacJam.Gameplay.Magnetic;
using SenacJam.Gameplay.Persistence;
using SenacJam.Gameplay.Puzzles;
using SenacJam.Gameplay.Robots;
using SenacJam.UI.Pause;
using SenacJam.UI.Save;
using SenacJam.UI.Standby;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SenacJam.EditorTools
{
    public static class WorldPersistenceSceneSetup
    {
        private const string MainScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Tools/Senac Jam/Save/Configure Main Scene")]
        public static void ConfigureMainScene()
        {
            SceneAsset sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath);
            if (sceneAsset == null)
            {
                Debug.LogError($"[SaveService] Cena não encontrada: {MainScenePath}");
                return;
            }

            UnityEngine.SceneManagement.Scene scene =
                EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            int configured = 0;
            var usedIds = new HashSet<string>(StringComparer.Ordinal);

            configured += ConfigureComponents(
                UnityEngine.Object.FindObjectsByType<RobotMovement>(FindObjectsSortMode.None),
                usedIds);
            configured += ConfigureComponents(
                UnityEngine.Object.FindObjectsByType<RobotPartCollectible>(FindObjectsSortMode.None),
                usedIds);
            configured += ConfigureComponents(
                UnityEngine.Object.FindObjectsByType<ColorLever>(FindObjectsSortMode.None),
                usedIds);
            configured += ConfigureComponents(
                UnityEngine.Object.FindObjectsByType<PuzzleDoor>(FindObjectsSortMode.None),
                usedIds);
            configured += ConfigureComponents(
                UnityEngine.Object.FindObjectsByType<MagneticCargo>(FindObjectsSortMode.None),
                usedIds);
            configured += ConfigureComponents(
                UnityEngine.Object.FindObjectsByType<MagneticSocket>(FindObjectsSortMode.None),
                usedIds);
            configured += ConfigureComponents(
                UnityEngine.Object.FindObjectsByType<RobotObjectiveProgress>(FindObjectsSortMode.None),
                usedIds);
            configured += ConfigureComponents(
                UnityEngine.Object.FindObjectsByType<MagneticInteractionTarget>(
                    FindObjectsSortMode.None),
                usedIds);
            configured += ConfigureComponents(
                UnityEngine.Object.FindObjectsByType<PressureButton>(FindObjectsSortMode.None),
                usedIds);
            configured += ConfigureComponents(
                UnityEngine.Object.FindObjectsByType<RobotCombinationController>(
                    FindObjectsSortMode.None),
                usedIds);
            ConfigureRobotVisuals();

            EnsureSceneIntegration<WorldPersistenceCoordinator>(scene.GetRootGameObjects(),
                "__WorldPersistence");
            StandbyController standby = EnsureSceneIntegration<StandbyController>(
                scene.GetRootGameObjects(), "__StandbyController");
            ConfigureStandbyUi(standby);
            AutosaveIndicator autosave = EnsureSceneIntegration<AutosaveIndicator>(
                scene.GetRootGameObjects(), "__AutosaveIndicator");
            ConfigureAutosaveUi(autosave);
            ConfigurePauseMenuPrefab();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            SavePersistenceTools.ValidatePersistentIds();
            Debug.Log($"[SaveService] IDs configurados: {configured}. Cena salva: {MainScenePath}");
        }

        private static void ConfigureStandbyUi(StandbyController controller)
        {
            Transform uiTransform = controller.transform.Find("StandbyUI");
            GameObject ui = uiTransform != null ? uiTransform.gameObject :
                new GameObject("StandbyUI", typeof(RectTransform), typeof(Canvas),
                    typeof(CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster),
                    typeof(CanvasGroup), typeof(Image));
            ui.transform.SetParent(controller.transform, false);
            Canvas canvas = ui.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            RectTransform uiRect = ui.GetComponent<RectTransform>();
            uiRect.anchorMin = Vector2.zero;
            uiRect.anchorMax = Vector2.one;
            uiRect.offsetMin = Vector2.zero;
            uiRect.offsetMax = Vector2.zero;
            CanvasGroup group = ui.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            Image background = ui.GetComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.2f);
            background.raycastTarget = false;

            TMP_Text prompt = ui.GetComponentInChildren<TMP_Text>(true);
            if (prompt == null)
            {
                GameObject text = new GameObject("Prompt", typeof(RectTransform),
                    typeof(TextMeshProUGUI));
                text.transform.SetParent(ui.transform, false);
                RectTransform textRect = text.GetComponent<RectTransform>();
                textRect.anchorMin = new Vector2(0.1f, 0.04f);
                textRect.anchorMax = new Vector2(0.9f, 0.16f);
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;
                prompt = text.GetComponent<TextMeshProUGUI>();
                prompt.alignment = TextAlignmentOptions.Center;
                prompt.fontSize = 24f;
                prompt.color = new Color(0.92f, 0.92f, 0.92f, 1f);
            }
            prompt.text = "APERTE QUALQUER BOTÃO";

            SerializedObject serialized = new SerializedObject(controller);
            serialized.FindProperty("standbyCanvasGroup").objectReferenceValue = group;
            serialized.FindProperty("promptLabel").objectReferenceValue = prompt;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureAutosaveUi(AutosaveIndicator indicator)
        {
            Transform uiTransform = indicator.transform.Find("AutosaveUI");
            GameObject ui = uiTransform != null ? uiTransform.gameObject :
                new GameObject("AutosaveUI", typeof(RectTransform), typeof(Canvas),
                    typeof(CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster),
                    typeof(CanvasGroup));
            ui.transform.SetParent(indicator.transform, false);
            Canvas canvas = ui.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            RectTransform uiRect = ui.GetComponent<RectTransform>();
            uiRect.anchorMin = Vector2.zero;
            uiRect.anchorMax = Vector2.one;
            uiRect.offsetMin = Vector2.zero;
            uiRect.offsetMax = Vector2.zero;
            CanvasGroup group = ui.GetComponent<CanvasGroup>();
            group.alpha = 0f;

            TMP_Text label = ui.GetComponentInChildren<TMP_Text>(true);
            if (label == null)
            {
                GameObject text = new GameObject("Label", typeof(RectTransform),
                    typeof(TextMeshProUGUI));
                text.transform.SetParent(ui.transform, false);
                RectTransform textRect = text.GetComponent<RectTransform>();
                textRect.anchorMin = new Vector2(0.78f, 0.92f);
                textRect.anchorMax = new Vector2(0.98f, 0.98f);
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;
                label = text.GetComponent<TextMeshProUGUI>();
                label.alignment = TextAlignmentOptions.Center;
                label.fontSize = 16f;
                label.color = Color.white;
            }

            SerializedObject serialized = new SerializedObject(indicator);
            serialized.FindProperty("canvasGroup").objectReferenceValue = group;
            serialized.FindProperty("label").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureRobotVisuals()
        {
            foreach (RobotMovement robot in UnityEngine.Object.FindObjectsByType<RobotMovement>(
                         FindObjectsSortMode.None))
            {
                RobotStandbyVisual visual = robot.GetComponent<RobotStandbyVisual>();
                if (visual == null)
                    visual = robot.gameObject.AddComponent<RobotStandbyVisual>();
                SerializedObject serialized = new SerializedObject(visual);
                serialized.FindProperty("eyeRenderers").arraySize = 0;
                Renderer[] renderers = robot.GetComponentsInChildren<Renderer>(true);
                SerializedProperty rendererProperty = serialized.FindProperty("eyeRenderers");
                rendererProperty.arraySize = renderers.Length;
                for (int i = 0; i < renderers.Length; i++)
                    rendererProperty.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
                serialized.FindProperty("eyeLights").arraySize = 0;
                Light[] lights = robot.GetComponentsInChildren<Light>(true);
                SerializedProperty lightProperty = serialized.FindProperty("eyeLights");
                lightProperty.arraySize = lights.Length;
                for (int i = 0; i < lights.Length; i++)
                    lightProperty.GetArrayElementAtIndex(i).objectReferenceValue = lights[i];
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        [MenuItem("Tools/Senac Jam/Save/Configure Pause Menu")]
        public static void ConfigurePauseMenuPrefab()
        {
            const string prefabPath = "Assets/UI/Pause/PauseMenu.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                PauseMenu pauseMenu = root.GetComponent<PauseMenu>();
                if (pauseMenu == null)
                {
                    Debug.LogError("[SaveService] PauseMenu.prefab não possui PauseMenu.");
                    return;
                }

                Button[] buttons = root.GetComponentsInChildren<Button>(true);
                Button exitButton = FindButton(buttons, "EXIT");
                if (exitButton != null && FindButton(buttons, "NEW GAME") == null)
                {
                    Button newGame = UnityEngine.Object.Instantiate(exitButton, exitButton.transform.parent);
                    newGame.name = "NEW GAME";
                    newGame.transform.SetSiblingIndex(exitButton.transform.GetSiblingIndex());
                    SetButtonText(newGame, "NOVO JOGO");
                }

                buttons = root.GetComponentsInChildren<Button>(true);
                Button styleButton = FindButton(buttons, "EXIT") ?? buttons[0];
                GameObject screen = root.transform.Find("NewGameConfirmation")?.gameObject;
                if (screen == null)
                    screen = CreateConfirmationScreen(root.transform, styleButton);

                Button confirm = FindButton(screen.GetComponentsInChildren<Button>(true), "CONFIRM");
                Button cancel = FindButton(screen.GetComponentsInChildren<Button>(true), "CANCEL");
                if (confirm == null)
                {
                    confirm = CloneScreenButton(styleButton, screen.transform, "CONFIRM",
                        "CONFIRMAR NOVO JOGO", 0.38f);
                }
                if (cancel == null)
                {
                    cancel = CloneScreenButton(styleButton, screen.transform, "CANCEL",
                        "CANCELAR", 0.22f);
                }

                SerializedObject serialized = new SerializedObject(pauseMenu);
                serialized.FindProperty("newGameScreen").objectReferenceValue = screen;
                serialized.FindProperty("newGameConfirmButton").objectReferenceValue = confirm;
                serialized.FindProperty("newGameCancelButton").objectReferenceValue = cancel;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log("[SaveService] PauseMenu.prefab configurado com NOVO JOGO e confirmação.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Button FindButton(Button[] buttons, string name)
        {
            foreach (Button button in buttons)
                if (button != null &&
                    string.Equals(button.name, name, StringComparison.OrdinalIgnoreCase))
                    return button;
            return null;
        }

        private static void SetButtonText(Button button, string text)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = text;
        }

        private static GameObject CreateConfirmationScreen(Transform parent, Button styleButton)
        {
            var screen = new GameObject("NewGameConfirmation", typeof(RectTransform),
                typeof(CanvasGroup), typeof(Image));
            screen.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)screen.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = screen.GetComponent<Image>();
            image.color = new Color(0.015f, 0.02f, 0.04f, 0.98f);
            image.raycastTarget = true;

            GameObject title = new GameObject("ConfirmationTitle", typeof(RectTransform),
                typeof(TextMeshProUGUI));
            title.transform.SetParent(screen.transform, false);
            RectTransform titleRect = (RectTransform)title.transform;
            titleRect.anchorMin = new Vector2(0.15f, 0.58f);
            titleRect.anchorMax = new Vector2(0.85f, 0.75f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            TMP_Text titleText = title.GetComponent<TMP_Text>();
            titleText.text = "REINICIAR TODO O PROGRESSO?";
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.fontSize = 30f;
            titleText.color = Color.white;
            return screen;
        }

        private static Button CloneScreenButton(Button styleButton, Transform parent,
            string name, string label, float y)
        {
            Button button = UnityEngine.Object.Instantiate(styleButton, parent);
            button.name = name;
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.25f, y);
            rect.anchorMax = new Vector2(0.75f, y + 0.1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            SetButtonText(button, label);
            return button;
        }

        private static T EnsureSceneIntegration<T>(GameObject[] roots, string objectName)
            where T : Component
        {
            foreach (GameObject root in roots)
            {
                T existing = root.GetComponentInChildren<T>(true);
                if (existing != null)
                    return existing;
            }

            GameObject integrationObject = new GameObject(objectName);
            Undo.RegisterCreatedObjectUndo(integrationObject, $"Create {objectName}");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(integrationObject,
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            return integrationObject.AddComponent<T>();
        }

        private static int ConfigureComponents<T>(
            IReadOnlyList<T> components,
            HashSet<string> usedIds) where T : Component
        {
            int configured = 0;
            foreach (T component in components)
            {
                if (component == null)
                    continue;

                SaveableEntity entity = component.GetComponent<SaveableEntity>();
                if (entity == null)
                {
                    entity = Undo.AddComponent<SaveableEntity>(component.gameObject);
                    configured++;
                }

                SerializedObject serialized = new SerializedObject(entity);
                SerializedProperty id = serialized.FindProperty("persistentId");
                if (string.IsNullOrWhiteSpace(id.stringValue) ||
                    !usedIds.Add(id.stringValue))
                {
                    string newId = Guid.NewGuid().ToString("N");
                    while (!usedIds.Add(newId))
                        newId = Guid.NewGuid().ToString("N");
                    id.stringValue = newId;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    configured++;
                }
            }

            return configured;
        }
    }
}
