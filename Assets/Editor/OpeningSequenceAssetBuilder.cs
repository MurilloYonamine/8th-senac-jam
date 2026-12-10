/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Gera os prefabs, fontes SDF e a demonstração da Opening Sequence.
 */
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using SenacJam.Gameplay.OpeningSequence;
using SenacJam.UI.EnvironmentalText;

namespace SenacJam.Editor
{
    public static class OpeningSequenceAssetBuilder
    {
        private const string FontFolder = "Assets/UI/Fonts";
        private const string PrefabFolder = "Assets/UI/EnvironmentalText/Prefabs";
        private const string StylePath =
            "Assets/ScriptableObjects/OpeningSequence/EnvironmentalTextStyle.asset";
        private const string DefinitionPath =
            "Assets/ScriptableObjects/OpeningSequence/OpeningSequenceDefinition.asset";
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Senac Jam/Opening Sequence/Gerar demonstração")]
        public static void BuildDemo()
        {
            EnsureFolders();
            AssetDatabase.Refresh();
            Dictionary<string, TMP_FontAsset> fonts = BuildFontAssets();
            EnvironmentalTextStyle style =
                EnsureStyle();
            OpeningSequenceDefinition definition = BuildDefinition();
            if (!fonts.TryGetValue("Regular", out TMP_FontAsset regular))
                regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                    $"{FontFolder}/BarlowSemiCondensed-Regular SDF.asset");
            if (regular == null)
                throw new InvalidOperationException("Barlow Semi Condensed Regular SDF ausente.");
            TMP_FontAsset light = GetFont(fonts, "Light", regular);
            TMP_FontAsset medium = GetFont(fonts, "Medium", regular);
            TMP_FontAsset semiBold = GetFont(fonts, "SemiBold", regular);
            GameObject creditPrefab = BuildCreditPrefab(
                light, semiBold, style);
            GameObject tutorialPrefab = BuildTutorialPrefab(
                medium, style);
            ConfigureScene(definition, creditPrefab, tutorialPrefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[OpeningSequence] Prefabs, fontes e demonstração atualizados.");
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Editor");
            EnsureFolder("Assets/UI");
            EnsureFolder(FontFolder);
            EnsureFolder("Assets/ScriptableObjects");
            EnsureFolder("Assets/ScriptableObjects/OpeningSequence");
            EnsureFolder(PrefabFolder);
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Dictionary<string, TMP_FontAsset> BuildFontAssets()
        {
            var result = new Dictionary<string, TMP_FontAsset>();
            foreach (string weight in new[] { "Light", "Regular", "Medium", "SemiBold" })
            {
                string fontPath = $"{FontFolder}/BarlowSemiCondensed-{weight}.ttf";
                string assetPath = $"{FontFolder}/BarlowSemiCondensed-{weight} SDF.asset";
                Font font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
                if (font == null)
                    continue;

                TMP_FontAsset asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
                if (asset == null || !HasAtlas(asset))
                {
                    if (asset != null)
                        AssetDatabase.DeleteAsset(assetPath);
                    asset = TMP_FontAsset.CreateFontAsset(
                        font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                        AtlasPopulationMode.Dynamic, true);
                    asset.name = $"BarlowSemiCondensed-{weight} SDF";
                    AssetDatabase.CreateAsset(asset, assetPath);
                    ConfigureFontAtlas(asset, asset.name);
                    asset.TryAddCharacters(
                        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
                        "ÁÉÍÓÚÀÂÃÇÊÔÕáéíóúàâãçêôõ0123456789 []+-/:—");
                }

                asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                EditorUtility.SetDirty(asset);
                result[weight] = asset;
            }
            return result;
        }

        private static bool HasAtlas(TMP_FontAsset asset)
        {
            return asset != null && asset.atlasTextures != null &&
                asset.atlasTextures.Length > 0 && asset.atlasTextures[0] != null &&
                asset.material != null;
        }

        private static void ConfigureFontAtlas(TMP_FontAsset asset, string name)
        {
            Texture2D atlas = new Texture2D(
                1024, 1024, TextureFormat.Alpha8, false);
            atlas.name = $"{name} Atlas";
            AssetDatabase.AddObjectToAsset(atlas, asset);
            Material material = new Material(
                Shader.Find("TextMeshPro/Distance Field"));
            material.name = $"{name} Material";
            material.SetTexture(ShaderUtilities.ID_MainTex, atlas);
            material.SetFloat(ShaderUtilities.ID_GradientScale, 10f);
            material.SetFloat(ShaderUtilities.ID_TextureWidth, 1024f);
            material.SetFloat(ShaderUtilities.ID_TextureHeight, 1024f);
            AssetDatabase.AddObjectToAsset(material, asset);
            asset.atlasTextures = new[] { atlas };
            asset.material = material;
            EditorUtility.SetDirty(asset);
        }

        private static EnvironmentalTextStyle EnsureStyle()
        {
            EnvironmentalTextStyle style =
                AssetDatabase.LoadAssetAtPath<EnvironmentalTextStyle>(StylePath);
            if (style != null)
                return style;

            style = ScriptableObject.CreateInstance<EnvironmentalTextStyle>();
            AssetDatabase.CreateAsset(style, StylePath);
            return style;
        }

        private static TMP_FontAsset GetFont(
            Dictionary<string, TMP_FontAsset> fonts, string weight,
            TMP_FontAsset fallback)
        {
            return fonts.TryGetValue(weight, out TMP_FontAsset font)
                ? font : fallback;
        }

        private static GameObject BuildCreditPrefab(
            TMP_FontAsset roleFont, TMP_FontAsset nameFont,
            EnvironmentalTextStyle style)
        {
            string path = $"{PrefabFolder}/EnvironmentalCredit.prefab";
            GameObject root = new GameObject("EnvironmentalCredit");
            EnvironmentalTextAnimator animator =
                root.AddComponent<EnvironmentalTextAnimator>();
            EnvironmentalCredit credit = root.AddComponent<EnvironmentalCredit>();

            TextMeshPro role = CreateText(root.transform, "Role", roleFont, 0.28f,
                "UMA PRODUÇÃO", new Vector3(0f, 0f, 0f));
            TextMeshPro name = CreateText(root.transform, "Name", nameFont, 0.42f,
                "NOME DO INTEGRANTE", new Vector3(0f, -0.35f, 0f));

            SetObjectReferences(animator, "animatedTexts",
                new UnityEngine.Object[] { role, name });
            SetObjectReference(animator, "decorativeLine", null);
            SetObjectReference(credit, "role", role);
            SetObjectReference(credit, "name", name);
            SetObjectReference(credit, "style", style);
            SetString(credit, "roleText", "UMA PRODUÇÃO");
            SetString(credit, "nameText", "NOME DO INTEGRANTE");
            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject BuildTutorialPrefab(
            TMP_FontAsset font, EnvironmentalTextStyle style)
        {
            string path = $"{PrefabFolder}/EnvironmentalTutorial.prefab";
            GameObject root = new GameObject("EnvironmentalTutorial");
            EnvironmentalTextAnimator animator =
                root.AddComponent<EnvironmentalTextAnimator>();
            EnvironmentalTutorial tutorial = root.AddComponent<EnvironmentalTutorial>();

            TextMeshPro command = CreateText(root.transform, "Command", font, 0.3f,
                "[L] / [R]", new Vector3(0f, 0f, 0f));
            TextMeshPro instruction = CreateText(root.transform, "Instruction", font, 0.3f,
                "MOVER", new Vector3(0f, -0.3f, 0f));

            SetObjectReferences(animator, "animatedTexts",
                new UnityEngine.Object[] { command, instruction });
            SetObjectReference(animator, "decorativeLine", null);
            SetObjectReference(tutorial, "command", command);
            SetObjectReference(tutorial, "instruction", instruction);
            SetObjectReference(tutorial, "style", style);
            SetString(tutorial, "commandText", "[L] / [R]");
            SetString(tutorial, "instructionText", "MOVER");
            SetColor(tutorial, "tutorialColor", new Color(0.7f, 0.85f, 1f, 1f));
            SetBool(tutorial, "useColorOverride", true);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static TextMeshPro CreateText(
            Transform parent, string objectName, TMP_FontAsset font, float size,
            string value, Vector3 position)
        {
            GameObject go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            TextMeshPro text = go.AddComponent<TextMeshPro>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.color = new Color(0.9f, 0.92f, 0.95f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            text.characterSpacing = 2f;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        private static OpeningSequenceDefinition BuildDefinition()
        {
            OpeningSequenceDefinition definition =
                AssetDatabase.LoadAssetAtPath<OpeningSequenceDefinition>(DefinitionPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<OpeningSequenceDefinition>();
                AssetDatabase.CreateAsset(definition, DefinitionPath);
            }

            SerializedObject serialized = new SerializedObject(definition);
            serialized.FindProperty("sequenceId").stringValue = "opening-sequence-v1";
            SerializedProperty stages = serialized.FindProperty("stages");
            StageData[] data =
            {
                Stage("presentation", "Apresentação", "UMA PRODUÇÃO",
                    "8TH SENAC JAM", "", "APRESENTAÇÃO", "None",
                    "AnyRobot", 0f, true),
                Stage("move-a", "Movimentação de A", "PROGRAMAÇÃO",
                    "MURILLO GOMES YONAMINE", "[L]", "MOVER A", "MoveA",
                    "AnyRobot", 1.25f, true),
                Stage("move-v", "Movimentação de V", "FUNÇÃO V",
                    "INTEGRANTE V", "[R]", "MOVER V", "MoveV",
                    "AnyRobot", 1.25f, true),
                Stage("magnetic-a", "Magnetismo de A", "FUNÇÃO A",
                    "INTEGRANTE A", "[LT]", "MAGNETISMO DE A", "MagneticA",
                    "AnyRobot", 0f, true),
                Stage("magnetic-v", "Magnetismo de V", "FUNÇÃO V",
                    "INTEGRANTE V", "[RT]", "MAGNETISMO DE V", "MagneticV",
                    "AnyRobot", 0f, true),
                Stage("lever", "Alavancas", "FUNÇÃO PUZZLE",
                    "INTEGRANTE PUZZLE", "", "ALAVANCAS ABREM PORTAS PERMANENTEMENTE",
                    "LeverActivated", "AnyRobot", 0f, true),
                Stage("pressure-button", "Botões de pressão", "", "", "",
                    "UTILIZE PESO PARA ATIVAR OS BOTÕES", "PressureButtonPressed",
                    "AnyRobot", 0f, true),
                Stage("combine-av", "Combinação AV", "FUNÇÃO AV",
                    "INTEGRANTE AV", "[F]", "APROXIME OS ROBÔS PARA COMBINÁ-LOS",
                    "CombineAV", "AnyRobot", 0f, true),
                Stage("magnetic-av", "Magnetismo AV", "", "", "[LT + RT]",
                    "AV INTERAGE COM OBJETOS ROXOS", "MagneticAV",
                    "AnyRobot", 0f, true),
                Stage("title", "Título", "APRESENTA",
                    "TÍTULO DO JOGO", "", "", "EnterRegion",
                    "BothRobots", 0f, true, "opening-title")
            };

            stages.arraySize = data.Length;
            for (int i = 0; i < data.Length; i++)
                WriteStage(stages.GetArrayElementAtIndex(i), data[i]);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static void WriteStage(SerializedProperty property, StageData data)
        {
            property.FindPropertyRelative("id").stringValue = data.Id;
            property.FindPropertyRelative("internalName").stringValue = data.Name;
            property.FindPropertyRelative("tutorialText").stringValue = data.Tutorial;
            property.FindPropertyRelative("tutorialCommand").stringValue = data.Command;
            property.FindPropertyRelative("creditRole").stringValue = data.Role;
            property.FindPropertyRelative("creditName").stringValue = data.Credit;
            property.FindPropertyRelative("minimumPresentationTime").floatValue = 3f;
            property.FindPropertyRelative("waitForMinimumPresentation").boolValue = data.Wait;
            SerializedProperty condition = property.FindPropertyRelative("condition");
            condition.FindPropertyRelative("type").enumValueIndex =
                EnumIndex<OpeningStageConditionType>(data.ConditionType);
            condition.FindPropertyRelative("targetId").stringValue = data.Target;
            condition.FindPropertyRelative("regionRequirement").enumValueIndex =
                EnumIndex<OpeningRegionRequirement>(data.Requirement);
            condition.FindPropertyRelative("requiredDistance").floatValue = data.Distance;
        }

        private static void ConfigureScene(
            OpeningSequenceDefinition definition,
            GameObject creditPrefab, GameObject tutorialPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            GameObject root = GameObject.Find("Opening Sequence Demo");
            if (root != null)
                UnityEngine.Object.DestroyImmediate(root);
            root = new GameObject("Opening Sequence Demo");

            OpeningSequenceController controller =
                root.AddComponent<OpeningSequenceController>();
            var presentations = new List<OpeningStagePresentation>();
            string[] ids = { "presentation", "move-a", "move-v", "magnetic-a",
                "magnetic-v", "lever", "pressure-button", "combine-av",
                "magnetic-av", "title" };

            for (int i = 0; i < ids.Length; i++)
            {
                GameObject stageObject = new GameObject($"Stage_{ids[i]}");
                stageObject.transform.SetParent(root.transform, false);
                OpeningStagePresentation presentation =
                    stageObject.AddComponent<OpeningStagePresentation>();
                SetString(presentation, "stageId", ids[i]);

                GameObject credit = null;
                GameObject tutorial = null;
                if (i == 0 || i == 1 || i == 2 || i == 3 || i == 4 ||
                    i == 5 || i == 7 || i == 9)
                {
                    credit = (GameObject)PrefabUtility.InstantiatePrefab(
                        creditPrefab, stageObject.transform);
                    credit.transform.position = CreditPosition(i);
                    credit.transform.rotation = CreditRotation(i);
                }
                if (i > 0 && i < 9)
                {
                    tutorial = (GameObject)PrefabUtility.InstantiatePrefab(
                        tutorialPrefab, stageObject.transform);
                    tutorial.transform.position = TutorialPosition(i);
                    tutorial.transform.rotation = TutorialRotation(i);
                    SetTutorialColor(tutorial, i);
                }

                OpeningStageTrigger activationRegion = null;
                if (i > 0 && i < 9)
                    activationRegion = CreatePresentationRegion(
                        root.transform, ids[i], PresentationRegionPosition(i),
                        controller);

                if (credit != null)
                    SetCreditPreview(credit, ids[i]);
                SetObjectReference(presentation, "credit",
                    credit != null ? credit.GetComponent<EnvironmentalCredit>() : null);
                SetObjectReference(presentation, "tutorial",
                    tutorial != null ? tutorial.GetComponent<EnvironmentalTutorial>() : null);
                SetObjectReference(presentation, "activationRegion", activationRegion);
                presentations.Add(presentation);
            }

            GameObject triggerObject = new GameObject("OpeningTitleRegion");
            triggerObject.transform.SetParent(root.transform, false);
            triggerObject.transform.position = new Vector3(3.34f, 0.5f, 14f);
            BoxCollider triggerCollider = triggerObject.AddComponent<BoxCollider>();
            triggerCollider.isTrigger = true;
            triggerCollider.size = new Vector3(4f, 2f, 4f);
            OpeningStageTrigger trigger = triggerObject.AddComponent<OpeningStageTrigger>();
            SetString(trigger, "regionId", "opening-title");
            SetObjectReference(trigger, "controller", controller);
            SetEnum(trigger, "requirement", OpeningRegionRequirement.BothRobots);
            SetObjectReference(
                presentations[9], "activationRegion", trigger);

            SerializedObject controllerSerialized = new SerializedObject(controller);
            controllerSerialized.FindProperty("definition").objectReferenceValue = definition;
            SerializedProperty presentationList =
                controllerSerialized.FindProperty("presentations");
            presentationList.arraySize = presentations.Count;
            for (int i = 0; i < presentations.Count; i++)
                presentationList.GetArrayElementAtIndex(i).objectReferenceValue =
                    presentations[i];
            controllerSerialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Vector3 CreditPosition(int index)
        {
            switch (index)
            {
                case 0: return new Vector3(9f, 2.8f, 20.2f);
                case 1: return new Vector3(3f, 2.4f, 18.8f);
                case 2: return new Vector3(15f, 2.4f, 18.8f);
                case 3: return new Vector3(3f, 2.4f, 10.2f);
                case 4: return new Vector3(15f, 2.4f, 10.2f);
                case 5: return new Vector3(9f, 2.8f, 9.2f);
                case 7: return new Vector3(9f, 2.8f, 18.8f);
                case 9: return new Vector3(3.34f, 2.6f, 14f);
                default: return new Vector3(9f, 2.4f, 14.5f);
            }
        }

        private static Quaternion CreditRotation(int index)
        {
            return index == 1 || index == 3
                ? Quaternion.Euler(0f, 90f, 0f)
                : index == 2 || index == 4
                    ? Quaternion.Euler(0f, -90f, 0f)
                    : Quaternion.Euler(0f, 180f, 0f);
        }

        private static Vector3 TutorialPosition(int index)
        {
            switch (index)
            {
                case 1: return new Vector3(3f, 0.08f, 17f);
                case 2: return new Vector3(15f, 0.08f, 17f);
                case 3: return new Vector3(3f, 0.08f, 12f);
                case 4: return new Vector3(15f, 0.08f, 12f);
                case 5: return new Vector3(9f, 0.08f, 10.8f);
                case 6: return new Vector3(9f, 0.08f, 13.2f);
                case 7: return new Vector3(9f, 0.08f, 17f);
                case 8: return new Vector3(9f, 0.08f, 11.8f);
                default: return new Vector3(9f, 0.08f, 14.5f);
            }
        }

        private static Quaternion TutorialRotation(int index) =>
            Quaternion.Euler(90f, 0f, 0f);

        private static Vector3 PresentationRegionPosition(int index)
        {
            switch (index)
            {
                case 1: return new Vector3(3f, 0.5f, 17f);
                case 2: return new Vector3(15f, 0.5f, 17f);
                case 3: return new Vector3(3f, 0.5f, 12f);
                case 4: return new Vector3(15f, 0.5f, 12f);
                case 5: return new Vector3(9f, 0.5f, 10.8f);
                case 6: return new Vector3(9f, 0.5f, 13.2f);
                case 7: return new Vector3(9f, 0.5f, 17f);
                case 8: return new Vector3(9f, 0.5f, 11.8f);
                default: return new Vector3(9f, 0.5f, 14.5f);
            }
        }

        private static OpeningStageTrigger CreatePresentationRegion(
            Transform parent, string stageId, Vector3 position,
            OpeningSequenceController controller)
        {
            GameObject region = new GameObject(
                $"OpeningPresentationRegion_{stageId}");
            region.transform.SetParent(parent, false);
            region.transform.position = position;
            BoxCollider collider = region.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = new Vector3(3.5f, 2f, 3.5f);
            OpeningStageTrigger trigger = region.AddComponent<OpeningStageTrigger>();
            SetString(trigger, "regionId", $"opening-presentation-{stageId}");
            SetObjectReference(trigger, "controller", controller);
            SetEnum(trigger, "requirement", OpeningRegionRequirement.AnyRobot);
            return trigger;
        }

        private static void SetTutorialColor(GameObject tutorial, int index)
        {
            Color color = index == 7 || index == 8
                ? new Color(0.78f, 0.45f, 0.9f, 1f)
                : index == 2 || index == 4
                    ? new Color(1f, 0.45f, 0.45f, 1f)
                    : new Color(0.45f, 0.75f, 1f, 1f);
            SetColor(tutorial.GetComponent<EnvironmentalTutorial>(),
                "tutorialColor", color);
            SetBool(tutorial.GetComponent<EnvironmentalTutorial>(),
                "useColorOverride", true);
        }

        private static void SetCreditPreview(GameObject credit, string id)
        {
            EnvironmentalCredit component = credit.GetComponent<EnvironmentalCredit>();
            SetString(component, "roleText", id == "presentation"
                ? "UMA PRODUÇÃO" : "FUNÇÃO DO INTEGRANTE");
            SetString(component, "nameText", id == "presentation"
                ? "8TH SENAC JAM" : "NOME PROVISÓRIO");
        }

        private static int EnumIndex<T>(string value) where T : Enum =>
            Array.IndexOf(Enum.GetNames(typeof(T)), value);

        private static void SetObjectReference(
            UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObjectReferences(
            UnityEngine.Object target, string propertyName, UnityEngine.Object[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(UnityEngine.Object target, string propertyName,
            string value)
        {
            if (target == null) return;
            SerializedObject serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBool(UnityEngine.Object target, string propertyName,
            bool value)
        {
            SerializedObject serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetColor(UnityEngine.Object target, string propertyName,
            Color value)
        {
            SerializedObject serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).colorValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnum<T>(UnityEngine.Object target, string propertyName,
            T value) where T : Enum
        {
            SerializedObject serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).enumValueIndex =
                EnumIndex(value.ToString());
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static int EnumIndex(string value) =>
            Array.IndexOf(Enum.GetNames(typeof(OpeningRegionRequirement)), value);

        private readonly struct StageData
        {
            public readonly string Id, Name, Role, Credit, Command, Tutorial;
            public readonly string ConditionType, Requirement, Target;
            public readonly float Distance;
            public readonly bool Wait;

            public StageData(string id, string name, string role, string credit,
                string command, string tutorial, string conditionType,
                string requirement, float distance, bool wait, string target)
            {
                Id = id; Name = name; Role = role; Credit = credit;
                Command = command; Tutorial = tutorial;
                ConditionType = conditionType; Requirement = requirement;
                Distance = distance; Wait = wait; Target = target;
            }
        }

        private static StageData Stage(string id, string name, string role,
            string credit, string command, string tutorial, string condition,
            string requirement, float distance, bool wait, string target = "")
        {
            return new StageData(id, name, role, credit, command, tutorial,
                condition, requirement, distance, wait, target);
        }
    }
}
