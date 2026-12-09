/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Captura screenshots reais da demonstração da Opening Sequence.
 */
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SenacJam.Gameplay.OpeningSequence;

namespace SenacJam.Editor
{
    public static class OpeningSequenceScreenshotRunner
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const string OutputFolder = "Screenshots/OpeningSequence";
        private static double _startedAt;
        private static int _captureIndex;
        private static bool _controllerStarted;

        [MenuItem("Senac Jam/Opening Sequence/Capturar screenshots")]
        public static void Capture()
        {
            Directory.CreateDirectory(OutputFolder);
            EditorSceneManager.OpenScene(ScenePath);
            _captureIndex = 0;
            _controllerStarted = false;
            _startedAt = EditorApplication.timeSinceStartup;
            EditorApplication.update -= CaptureFrame;
            EditorApplication.update += CaptureFrame;
            EditorApplication.isPlaying = true;
        }

        private static void CaptureFrame()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= CaptureFrame;
                return;
            }

            if (!_controllerStarted)
            {
                OpeningSequenceController controller =
                    Object.FindFirstObjectByType<OpeningSequenceController>();
                controller?.Begin();
                _controllerStarted = true;
                _startedAt = EditorApplication.timeSinceStartup;
                return;
            }

            double elapsed = EditorApplication.timeSinceStartup - _startedAt;
            if (_captureIndex >= 2)
            {
                if (elapsed < 0.75)
                    return;
                EditorApplication.update -= CaptureFrame;
                EditorApplication.isPlaying = false;
                EditorApplication.delayCall += () => EditorApplication.Exit(0);
                return;
            }

            if (elapsed < 1.5)
                return;

            string path = Path.Combine(OutputFolder,
                _captureIndex == 0 ? "opening-credit.png" : "opening-gameplay.png");
            ScreenCapture.CaptureScreenshot(path);
            _captureIndex++;
            _startedAt = EditorApplication.timeSinceStartup;
        }
    }
}
