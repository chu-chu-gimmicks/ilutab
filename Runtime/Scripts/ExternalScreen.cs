using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace ChuChuGimmicks.ILUTAB.Runtime
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ExternalScreen : UdonSharpBehaviour
    {
        [SerializeField] private GameObject _canvas;
        [SerializeField] private RectTransform _imageContainer;
        [SerializeField] private RawImage _rawImage;
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private Sprite _homeTexture;
        [SerializeField] private Sprite _backgroundTexture;

        [SerializeField] private bool _hideScreenWhenNoTablet;

        private void OnEnable()
        {
            if (_hideScreenWhenNoTablet && !Utilities.IsValid(_rawImage.texture))
            {
                _canvas.SetActive(false);
            }
        }

        public void SetTexture(Texture texture)
        {
            _rawImage.texture = texture;
            Texture currentTexture = _rawImage.texture;
            if (Utilities.IsValid(currentTexture))
            {
                _rawImage.rectTransform.localScale = GetImageScale(_imageContainer, currentTexture);
                _backgroundImage.sprite = _backgroundTexture;

                if (_hideScreenWhenNoTablet)
                {
                    _canvas.SetActive(true);
                }
            }
            else
            {
                _rawImage.rectTransform.localScale = Vector3.zero;
                _backgroundImage.sprite = _homeTexture;

                if (_hideScreenWhenNoTablet)
                {
                    _canvas.SetActive(false);
                }
            }
        }

        private static Vector3 GetImageScale(RectTransform container, Texture content)
        {
            if (!Utilities.IsValid(content)) { return Vector3.zero; }

            float containerAspectRatio = container.rect.width / container.rect.height;
            float contentAspectRatio = (float)content.width / content.height;

            return GetFitScale(containerAspectRatio, contentAspectRatio);
        }

        private static Vector3 GetFitScale(float containerAspectRatio, float contentAspectRatio)
        {
            return contentAspectRatio >= containerAspectRatio
                ? new Vector3(1f, containerAspectRatio / contentAspectRatio, 1f)
                : new Vector3(contentAspectRatio / containerAspectRatio, 1f, 1f);
        }
    }
}
