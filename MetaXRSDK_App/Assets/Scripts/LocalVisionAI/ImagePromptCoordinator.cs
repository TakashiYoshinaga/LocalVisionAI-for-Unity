// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Takashi Yoshinaga

using System;
using LiteRtLmUnity;
using R3;
using UnityEngine;

/// <summary>
/// Owns the Scene's UI and the shared <see cref="LlmDataSource"/>. The
/// managers stay free of UI types: this class forwards button clicks to them
/// and applies the values they report back.
/// </summary>
public class ImagePromptCoordinator : MonoBehaviour
{
    private const string CaptureLabel = "Search";
    private const string RetryLabel = "Retry Setup";

    [Header("Logic Managers")]
    [SerializeField] private ImageCaptureManager _imageCaptureManager;
    [SerializeField] private LlmManager _llmManager;
    [SerializeField] private ShowResultManager _showResultManager;
    [Header("UI Elements")]
    [SerializeField] private TMPro.TMP_Text _resultText;
    [SerializeField] private TMPro.TMP_Text _statusText;
    [SerializeField] private UnityEngine.UI.Button _captureButton;
    [SerializeField] private UnityEngine.UI.Button _closeResultButton;
    [SerializeField] private TMPro.TMP_InputField _userPromptInputField;
    [SerializeField] private UnityEngine.UI.ScrollRect _resultScrollRect;
    [SerializeField] private GameObject _resultPanel;
    [Tooltip("Covers the live preview with the picture that was sent to the AI.")]
    [SerializeField] private UnityEngine.UI.RawImage _sentImage;

    private readonly LlmDataSource _llmDataSource = new();

    private TMPro.TMP_Text _captureButtonLabel;
    private bool _captureAvailable;
    private bool _retryAvailable;
    private Texture2D _sentTexture;
    private IDisposable _imageSubscription;

    private void Start()
    {
        InitializeUI();
        _imageSubscription = _llmDataSource.ImageRequests.Subscribe(ShowSentImage);

        // The display subscribes first so that it also shows whatever the
        // other managers report while they start up.
        _showResultManager.Initialize(_llmDataSource, SetStatusText, SetResultText);
        _imageCaptureManager.Initialize(_llmDataSource, SetCaptureAvailable);
        _llmManager.Initialize(_llmDataSource, SetRetryAvailable);
    }

    private void InitializeUI()
    {
        if (_resultText == null)
        {
            Debug.LogError("ImagePromptCoordinator: the result text is not assigned.");
        }

        if (_statusText == null)
        {
            Debug.LogError("ImagePromptCoordinator: the status text is not assigned.");
        }

        if (_captureButton == null)
        {
            Debug.LogError("ImagePromptCoordinator: the Analyze Camera button is not assigned.");
        }
        else
        {
            _captureButtonLabel = _captureButton.GetComponentInChildren<TMPro.TMP_Text>();
            _captureButton.onClick.AddListener(OnCaptureButtonClicked);
            _captureButton.interactable = false;
        }

        if (_userPromptInputField == null)
        {
            Debug.LogError("ImagePromptCoordinator: the user prompt input is not assigned.");
        }

        if (_resultScrollRect == null)
        {
            Debug.LogError("ImagePromptCoordinator: the result scroll view is not assigned.");
        }

        if (_resultPanel == null)
        {
            Debug.LogError("ImagePromptCoordinator: the result panel is not assigned.");
        }
        else
        {
            _resultPanel.SetActive(false);
        }

        if (_closeResultButton == null)
        {
            Debug.LogError("ImagePromptCoordinator: the close result button is not assigned.");
        }
        else
        {
            _closeResultButton.onClick.AddListener(OnCloseResultButtonClicked);
        }
    }

    /// <summary>
    /// The single button does double duty: it retries a failed setup when one
    /// can be retried, and captures otherwise.
    /// </summary>
    private void OnCaptureButtonClicked()
    {
        if (_retryAvailable)
        {
            _llmManager.RetryModelSetup();
            return;
        }

        // Drop the previous answer before the managers report anything, so the
        // camera view is never left sharing the screen with a stale result.
        SetResultText(string.Empty);
        HideSentImage();

        _llmManager.SetUserPrompt(_userPromptInputField != null
            ? _userPromptInputField.text
            : string.Empty);
        _imageCaptureManager.CaptureCameraImage();
    }

    private void SetCaptureAvailable(bool available)
    {
        _captureAvailable = available;
        ApplyButtonState();
    }

    private void SetRetryAvailable(bool available)
    {
        _retryAvailable = available;
        ApplyButtonState();
    }

    private void ApplyButtonState()
    {
        if (_captureButton == null)
        {
            return;
        }

        _captureButton.interactable = _retryAvailable || _captureAvailable;

        if (_captureButtonLabel != null)
        {
            _captureButtonLabel.text = _retryAvailable ? RetryLabel : CaptureLabel;
        }
    }

    private void SetResultText(string text)
    {
        if (_resultText != null)
        {
            _resultText.text = text;

            if (_resultPanel != null)
            {
                _resultPanel.SetActive(!string.IsNullOrEmpty(text));
            }

            if (_resultScrollRect != null && !string.IsNullOrEmpty(text))
            {
                Canvas.ForceUpdateCanvases();
                _resultScrollRect.verticalNormalizedPosition = 1f;
            }
        }
    }

    private void SetStatusText(string text)
    {
        if (_statusText != null)
        {
            _statusText.text = text;
        }
    }

    private void OnCloseResultButtonClicked()
    {
        SetResultText(string.Empty);
        HideSentImage();
    }

    private void ShowSentImage(ImageRequest request)
    {
        if (_sentImage == null)
        {
            return;
        }

        if (_sentTexture == null)
        {
            _sentTexture = new Texture2D(2, 2);
        }

        _sentTexture.LoadImage(request.JpegData);
        _sentImage.texture = _sentTexture;
        if (_sentImage.TryGetComponent(out UnityEngine.UI.AspectRatioFitter fitter))
        {
            fitter.aspectRatio = request.Width / (float)request.Height;
        }

        _sentImage.gameObject.SetActive(true);
    }

    private void HideSentImage()
    {
        if (_sentImage != null)
        {
            _sentImage.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (_captureButton != null)
        {
            _captureButton.onClick.RemoveListener(OnCaptureButtonClicked);
        }

        if (_closeResultButton != null)
        {
            _closeResultButton.onClick.RemoveListener(OnCloseResultButtonClicked);
        }

        _imageSubscription?.Dispose();
        if (_sentTexture != null)
        {
            Destroy(_sentTexture);
        }

        _llmManager.Shutdown();
        _llmDataSource.Dispose();
    }
}
