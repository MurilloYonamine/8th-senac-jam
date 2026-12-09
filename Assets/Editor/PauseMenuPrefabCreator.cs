#if UNITY_EDITOR
/*
 * Autor: Murillo Gomes Yonamine
 * Data: 08/12/2026
 * Descrição: Cria o prefab reutilizável do menu de pausa.
 */
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SenacJam.UI.Pause;

namespace SenacJam.Editor
{
    public static class PauseMenuPrefabCreator
    {
        [MenuItem("Tools/Senac Jam/Create PauseMenu prefab")]
        public static void Create()
        {
            string folder = "Assets/UI/Pause";
            if (!AssetDatabase.IsValidFolder("Assets/UI"))
                AssetDatabase.CreateFolder("Assets", "UI");
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/UI", "Pause");

            GameObject root = new GameObject("PauseMenu", typeof(RectTransform), typeof(PauseMenu), typeof(PauseMenuAnimator));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            GameObject overlayObject = CreateUI("Overlay", root.transform);
            CanvasGroup overlay = overlayObject.AddComponent<CanvasGroup>();
            overlay.alpha = 0f;
            overlay.interactable = false;
            overlay.blocksRaycasts = false;
            Image overlayImage = overlayObject.AddComponent<Image>();
            overlayImage.color = new Color(0.015f, 0.02f, 0.04f, 1f);
            Stretch(overlayObject.GetComponent<RectTransform>());
            overlayObject.AddComponent<RectMask2D>();

            GameObject content = CreateUI("Content", root.transform);
            CanvasGroup contentGroup = content.AddComponent<CanvasGroup>();
            contentGroup.alpha = 0f;
            contentGroup.interactable = false;
            contentGroup.blocksRaycasts = false;
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0.5f, 0.5f);
            contentRect.anchorMax = new Vector2(0.5f, 0.5f);
            contentRect.sizeDelta = new Vector2(620f, 500f);

            GameObject titleMaskObject = CreateUI("TitleMask", content.transform);
            RectTransform titleMask = titleMaskObject.GetComponent<RectTransform>();
            titleMask.anchorMin = titleMask.anchorMax = new Vector2(0.5f, 0.5f);
            titleMask.sizeDelta = new Vector2(620f, 100f);
            titleMask.anchoredPosition = new Vector2(0f, 150f);
            titleMaskObject.AddComponent<RectMask2D>();

            TextMeshProUGUI title = CreateText("PAUSED", titleMaskObject.transform, 64f, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchoredPosition = Vector2.zero;
            title.rectTransform.sizeDelta = new Vector2(620f, 100f);

            GameObject lineObject = CreateUI("Line", content.transform);
            Image lineImage = lineObject.AddComponent<Image>();
            lineImage.color = new Color(1f, 0.72f, 0.2f);
            RectTransform line = lineObject.GetComponent<RectTransform>();
            line.anchorMin = line.anchorMax = new Vector2(0.5f, 0.5f);
            line.sizeDelta = new Vector2(620f, 4f);
            line.anchoredPosition = new Vector2(0f, 90f);

            string[] labels = { "RESUME", "RESTART", "MAIN MENU" };
            RectTransform[] options = new RectTransform[labels.Length];
            CanvasGroup[] optionGroups = new CanvasGroup[labels.Length];
            TMP_Text[] optionTexts = new TMP_Text[labels.Length];
            Button[] buttons = new Button[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                GameObject option = CreateUI(labels[i], content.transform);
                RectTransform optionRect = option.GetComponent<RectTransform>();
                optionRect.anchorMin = optionRect.anchorMax = new Vector2(0.5f, 0.5f);
                optionRect.sizeDelta = new Vector2(620f, 60f);
                optionRect.anchoredPosition = new Vector2(0f, 25f - i * 72f);
                buttons[i] = option.AddComponent<Button>();
                optionGroups[i] = option.AddComponent<CanvasGroup>();
                optionGroups[i].alpha = 0f;
                optionGroups[i].interactable = false;
                optionGroups[i].blocksRaycasts = false;
                TextMeshProUGUI text = CreateText(labels[i], option.transform, 30f, TextAlignmentOptions.Center);
                buttons[i].targetGraphic = text;
                Stretch(text.rectTransform);
                optionTexts[i] = text;
                options[i] = optionRect;
            }

            for (int i = 0; i < buttons.Length; i++)
            {
                Navigation navigation = buttons[i].navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.wrapAround = false;
                navigation.selectOnUp = i > 0 ? buttons[i - 1] : null;
                navigation.selectOnDown = i + 1 < buttons.Length ? buttons[i + 1] : null;
                navigation.selectOnLeft = null;
                navigation.selectOnRight = null;
                buttons[i].navigation = navigation;
            }

            SerializedObject animator = new SerializedObject(root.GetComponent<PauseMenuAnimator>());
            Set(animator, "overlay", overlay);
            Set(animator, "content", contentGroup);
            Set(animator, "title", title.rectTransform);
            Set(animator, "titleMask", titleMask);
            Set(animator, "line", line);
            Set(animator, "options", options);
            Set(animator, "optionGroups", optionGroups);
            Set(animator, "optionLabels", optionTexts);
            Set(animator, "optionButtons", buttons);
            animator.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject menu = new SerializedObject(root.GetComponent<PauseMenu>());
            Set(menu, "animator", root.GetComponent<PauseMenuAnimator>());
            menu.ApplyModifiedPropertiesWithoutUndo();

            string path = folder + "/PauseMenu.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject CreateUI(string name, Transform parent)
        {
            GameObject result = new GameObject(name, typeof(RectTransform));
            result.transform.SetParent(parent, false);
            return result;
        }

        private static TextMeshProUGUI CreateText(string value, Transform parent, float size, TextAlignmentOptions alignment)
        {
            GameObject textObject = CreateUI(value, parent);
            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Set(SerializedObject target, string property, Object value)
        {
            target.FindProperty(property).objectReferenceValue = value;
        }

        private static void Set(SerializedObject target, string property, Object[] values)
        {
            SerializedProperty array = target.FindProperty(property);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
#endif
