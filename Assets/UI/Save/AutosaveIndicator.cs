/*
 * Autor: Murillo Gomes Yonamine
 * Data: 10/12/2026
 * Descrição: Exibe o estado do autosave sem criar objetos durante o runtime.
 */
using DG.Tweening;
using SenacJam.Core.Services.Save;
using SenacJam.Core.Services.ServiceLocator;
using TMPro;
using UnityEngine;

namespace SenacJam.UI.Save
{
    public sealed class AutosaveIndicator : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text label;
        [SerializeField] private string savingText = "SALVANDO...";
        [SerializeField] private string savedText = "SALVO";
        [SerializeField] private string skippedText = "SALVAMENTO ADIADO";
        [SerializeField] private string failedText = "FALHA AO SALVAR";

        private ISaveService _saveService;
        private Sequence _sequence;

        private void OnEnable()
        {
            if (!ServiceLocator.TryGet(out _saveService))
                return;
            _saveService.SaveStarted += OnSaveStarted;
            _saveService.SaveCompleted += OnSaveCompleted;
            _saveService.SaveSkipped += OnSaveSkipped;
            _saveService.SaveFailed += OnSaveFailed;
            Hide();
        }

        private void OnDisable()
        {
            if (_saveService != null)
            {
                _saveService.SaveStarted -= OnSaveStarted;
                _saveService.SaveCompleted -= OnSaveCompleted;
                _saveService.SaveSkipped -= OnSaveSkipped;
                _saveService.SaveFailed -= OnSaveFailed;
            }
            _saveService = null;
            _sequence?.Kill();
        }

        private void OnSaveStarted()
        {
            if (label != null)
                label.text = savingText;
            Show();
        }

        private void OnSaveCompleted()
        {
            if (label != null)
                label.text = savedText;
            Show();
            if (canvasGroup == null)
                return;
            _sequence?.Kill();
            _sequence = DOTween.Sequence().SetUpdate(true)
                .AppendInterval(1.2f)
                .Append(canvasGroup.DOFade(0f, 0.35f));
        }

        private void OnSaveSkipped(string reason)
        {
            if (label != null)
                label.text = skippedText;
            ShowBriefly();
        }

        private void OnSaveFailed(string reason)
        {
            if (label != null)
                label.text = failedText;
            ShowBriefly();
        }

        private void ShowBriefly()
        {
            Show();
            if (canvasGroup == null)
                return;
            _sequence?.Kill();
            _sequence = DOTween.Sequence().SetUpdate(true)
                .AppendInterval(1.5f)
                .Append(canvasGroup.DOFade(0f, 0.35f));
        }

        private void Show()
        {
            if (canvasGroup == null)
                return;
            _sequence?.Kill();
            canvasGroup.alpha = 1f;
        }

        private void Hide()
        {
            if (canvasGroup != null)
                canvasGroup.alpha = 0f;
        }
    }
}
