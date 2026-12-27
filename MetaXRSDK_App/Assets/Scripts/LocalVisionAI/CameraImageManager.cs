// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Takashi Yoshinaga

using System;
using Meta.XR;
using Unity.Collections;
using UnityEngine;

/// <summary>
/// Shows the Quest passthrough camera as a live preview, and provides a snapshot
/// when another component needs to send the current frame to the AI. The camera
/// itself, and waiting for its permission, belong to
/// <see cref="PassthroughCameraAccess"/>.
/// </summary>
public sealed class CameraImageManager : MonoBehaviour
{
    [SerializeField] private PassthroughCameraAccess _cameraAccess;
    [SerializeField] private UnityEngine.UI.RawImage _previewImage;

    private bool _isReady;

    public event Action<bool> AvailabilityChanged;

    public bool IsReady => _isReady && _cameraAccess != null && _cameraAccess.IsPlaying;

    private void Start()
    {
        if (_previewImage != null)
        {
            // An empty RawImage draws solid white, so stay black until there is a picture.
            _previewImage.color = Color.black;
            _previewImage.raycastTarget = false;
        }

#if UNITY_EDITOR
        Texture2D editorTestImage = LiteRtLmUnity.EditorLlmSettings.LoadOrCreate().TestImage;
        if (editorTestImage != null)
        {
            // That still image is what gets analyzed in the Editor.
            ShowPreview(editorTestImage);
            enabled = false;
            return;
        }
#endif

        if (_cameraAccess == null)
        {
            Debug.LogError("CameraImageManager: the passthrough camera is not assigned.");
            enabled = false;
        }
    }

    private void Update()
    {
        bool ready = _cameraAccess.IsPlaying;
        if (ready == _isReady)
        {
            return;
        }

        if (ready)
        {
            ShowPreview(_cameraAccess.GetTexture());
        }

        SetReady(ready);
    }

    /// <summary>
    /// Copies the latest camera frame into a readable texture.
    /// The caller owns the returned texture and must destroy it.
    /// </summary>
    public bool TryCaptureFrame(out Texture2D frame)
    {
        frame = null;

        if (!IsReady)
        {
            return false;
        }

        Vector2Int size = _cameraAccess.CurrentResolution;
        NativeArray<Color32> pixels = _cameraAccess.GetColors();
        int pixelCount = size.x * size.y;
        if (!pixels.IsCreated || pixels.Length < pixelCount)
        {
            return false;
        }

        frame = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
        frame.SetPixelData(pixels, 0, 0);
        frame.Apply(false, false);
        return true;
    }

    /// <summary>Fills the preview, fitted inside its frame.</summary>
    private void ShowPreview(Texture image)
    {
        if (_previewImage == null || image == null)
        {
            return;
        }

        _previewImage.texture = image;
        _previewImage.color = Color.white;

        RectTransform rect = _previewImage.rectTransform;
        if (rect.parent is not RectTransform parent)
        {
            return;
        }

        float fitScale = Mathf.Min(
            parent.rect.width / image.width,
            parent.rect.height / image.height);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(image.width * fitScale, image.height * fitScale);
    }

    private void SetReady(bool ready)
    {
        if (_isReady == ready)
        {
            return;
        }

        _isReady = ready;
        AvailabilityChanged?.Invoke(ready);
    }

    private void OnDestroy()
    {
        SetReady(false);
    }
}
