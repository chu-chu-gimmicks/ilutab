using System;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Image;
using VRC.SDKBase;

namespace ChuChuGimmicks.ILUTAB.Runtime
{
    public partial class Manager
    {
        [SerializeField] private RectTransform _imageContainer;
        [SerializeField] private RawImage _rawImage;

        private IVRCImageDownload _imageDownload;

        private Quaternion _targetImageRotation = Quaternion.identity;
        private Vector3 _targetImageScale = Vector3.zero;

        private void OnEnableTextureHandler()
        {
            ResetImageHandler();
            Schedule();
        }

        private void OnDisableTextureHandler()
        {
            ResetImageHandler();
        }

        private void OnDropTextureHandler()
        {
            UpdateTexture(0f);
            ResetImageHandler();
        }

        private void ResetImageHandler()
        {
            _rawImage.rectTransform.localRotation = _targetImageRotation;
            _rawImage.rectTransform.localScale = _targetImageScale;
            // 次に Pickup したときに Image が初期化されてしまうので初期化しない
            //_targetImageRotation = Quaternion.identity;
            //_targetImageScale = Vector3.zero;
        }

        private VRCUrl GetCurrentImageUrl()
        {
            if (!Utilities.IsValid(_imageDownload)) { return null; }

            return _imageDownload.Url;
        }

        private void SetTexture(IVRCImageDownload imageDownload)
        {
            if (!Utilities.IsValid(imageDownload)) { return; }

            _rawImage.texture = null;
            if (Utilities.IsValid(_imageDownload))
            {
                _imageDownload.Dispose();
                _imageDownload = null;
            }

            _imageDownload = imageDownload;
            _rawImage.texture = imageDownload.Result;

            UpdateTexture();
        }

        private void ClearTexture()
        {
            _rawImage.texture = null;
            if (Utilities.IsValid(_imageDownload))
            {
                _imageDownload.Dispose();
                _imageDownload = null;
            }

            _targetImageRotation = Quaternion.identity;
            _targetImageScale = Vector3.zero;
            _rawImage.rectTransform.localRotation = _targetImageRotation;
            _rawImage.rectTransform.localScale = _targetImageScale;
        }

        private void UpdateTexture(float deltaTime = 1)
        {
            if (!Utilities.IsValid(_rawImage.texture)) { return; }

            int turns = CalculateTurns(_imageContainer.rotation, _rawImage.texture);
            _targetImageRotation = Quaternion.Euler(0f, 0f, turns * 90f);
            _targetImageScale = GetImageScale(_imageContainer, _rawImage.texture, turns);

            if (_rawImage.rectTransform.localRotation == _targetImageRotation && _rawImage.rectTransform.localScale == _targetImageScale) { return; }

            if (deltaTime >= 1f)
            {
                _rawImage.rectTransform.localRotation = _targetImageRotation;
                _rawImage.rectTransform.localScale = _targetImageScale;
            }
            else
            {
                _rawImage.rectTransform.localRotation = Quaternion.Lerp(_rawImage.rectTransform.localRotation, _targetImageRotation, deltaTime * 8f);
                _rawImage.rectTransform.localScale = Vector3.Lerp(_rawImage.rectTransform.localScale, _targetImageScale, deltaTime * 8f);
            }
        }

        private static int CalculateTurns(Quaternion sourceRotation, Texture texture)
        {
            Vector3 localUp = Quaternion.Inverse(sourceRotation) * Vector3.up;
            if (Mathf.Abs(localUp.z) <= Mathf.Cos(1f * Mathf.Deg2Rad))
            {
                return Mathf.Abs(localUp.x) >= Mathf.Abs(localUp.y)
                    ? localUp.x >= 0f ? 3 : 1
                    : localUp.y >= 0f ? 0 : 2;
            }
            else
            {
                if (!Utilities.IsValid(texture)) { return 0; }
                return texture.width >= texture.height ? 0 : 1;
            }
        }

        private static Vector3 GetImageScale(RectTransform container, Texture content, int turns)
        {
            if (!Utilities.IsValid(content)) { return Vector3.zero; }

            float containerAspectRatio = container.rect.width / container.rect.height;
            float contentAspectRatio = (float)content.width / (float)content.height;
            bool isSideways = (turns & 1) != 0;

            return GetFitScale(containerAspectRatio, contentAspectRatio, isSideways);
        }

        private static Vector3 GetFitScale(float containerAspectRatio, float contentAspectRatio, bool isSideways = false)
        {
            if (isSideways)
            {
                return contentAspectRatio >= 1f / containerAspectRatio
                    ? new Vector3(1f / containerAspectRatio, 1f / contentAspectRatio, 1f)
                    : new Vector3(1f * contentAspectRatio, 1f * containerAspectRatio, 1f);
            }
            else
            {
                return contentAspectRatio >= containerAspectRatio
                    ? new Vector3(1f, 1f / contentAspectRatio * containerAspectRatio, 1f)
                    : new Vector3(1f * contentAspectRatio / containerAspectRatio, 1f, 1f);
            }
        }

        private Texture GetTexture()
        {
            return _rawImage.texture;
        }
    }
}
