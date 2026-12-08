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

        private IVRCImageDownload _imageDownlod;

        private Quaternion _targetImageRotation = Quaternion.identity;
        private Vector3 _targetImageScale = Vector3.zero;

        private Texture GetTexture() { return _rawImage.texture; }

        private void OnEnableTextureHandler()
        {
            ResetImageHandler();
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

        private void SetTexture(IVRCImageDownload imageDownload, int turns)
        {
            if (!Utilities.IsValid(imageDownload)) { return; }

            _rawImage.texture = null;
            if (Utilities.IsValid(_imageDownlod))
            {
                _imageDownlod.Dispose();
                _imageDownlod = null;
            }

            _imageDownlod = imageDownload;
            _rawImage.texture = imageDownload.Result;

            if (TryGetImageRotation(_imageContainer.rotation, out int containerTurns))
            {
                turns = containerTurns;
            }
            _targetImageRotation = Quaternion.Euler(0f, 0f, turns * 90f);
            _targetImageScale = GetImageScale(_imageContainer, _rawImage.texture, turns);
            _rawImage.rectTransform.localRotation = _targetImageRotation;
            _rawImage.rectTransform.localScale = _targetImageScale;
        }

        private void ClearTexture()
        {
            _rawImage.texture = null;
            if (Utilities.IsValid(_imageDownlod))
            {
                _imageDownlod.Dispose();
                _imageDownlod = null;
            }

            _targetImageRotation = Quaternion.identity;
            _targetImageScale = Vector3.zero;
            _rawImage.rectTransform.localRotation = _targetImageRotation;
            _rawImage.rectTransform.localScale = _targetImageScale;
        }

        private void UpdateTexture(float deltaTime)
        {
            if (TryGetImageRotation(_imageContainer.rotation, out int turns))
            {
                _targetImageRotation = Quaternion.Euler(0f, 0f, turns * 90f);
                _targetImageScale = GetImageScale(_imageContainer, _rawImage.texture, turns);
            }

            _rawImage.rectTransform.localRotation = Quaternion.Lerp(_rawImage.rectTransform.localRotation, _targetImageRotation, deltaTime * 8f);
            _rawImage.rectTransform.localScale = Vector3.Lerp(_rawImage.rectTransform.localScale, _targetImageScale, deltaTime * 8f);
        }

        private static bool TryGetImageRotation(Quaternion sourceRotation, out int turns)
        {
            turns = 0;

            Vector3 localUp = Quaternion.Inverse(sourceRotation) * Vector3.up;
            if (Mathf.Abs(localUp.z) > Mathf.Cos(15f * Mathf.Deg2Rad)) { return false; }

            turns = Mathf.Abs(localUp.x) >= Mathf.Abs(localUp.y)
                ? localUp.x >= 0f ? 3 : 1
                : localUp.y >= 0f ? 0 : 2;

            return true;
        }

        private static Vector3 GetImageScale(RectTransform container, Texture content, int turns)
        {
            if (!Utilities.IsValid(content)) { return Vector3.zero; }

            float containerAspectRatio = container.rect.width / container.rect.height;
            float contentAspectRatio = (float)content.width / content.height;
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

        private int GetTurns()
        {
            return Mathf.FloorToInt((_targetImageRotation.eulerAngles.z + 45f) / 90f) & 3;
        }

        private void ApplyTurns(int turns)
        {
            _targetImageRotation = Quaternion.Euler(0f, 0f, turns * 90f);
            _targetImageScale = GetImageScale(_imageContainer, _rawImage.texture, turns);
            _rawImage.rectTransform.localRotation = _targetImageRotation;
            _rawImage.rectTransform.localScale = _targetImageScale;
        }
    }
}
