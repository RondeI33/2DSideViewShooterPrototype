using UnityEngine;
using UnityEngine.UI;

namespace CuteGoreShooter
{
    [RequireComponent(typeof(Toggle))]
    public sealed class ToggleSpriteSwap : MonoBehaviour
    {
        public Toggle toggle;
        public Image targetImage;
        public Sprite onSprite;
        public Sprite offSprite;

        private void Awake()
        {
            BindReferences();
            Apply();
        }

        private void OnEnable()
        {
            BindReferences();
            if (toggle != null)
            {
                toggle.onValueChanged.AddListener(OnToggleChanged);
            }
            Apply();
        }

        private void OnDisable()
        {
            if (toggle != null)
            {
                toggle.onValueChanged.RemoveListener(OnToggleChanged);
            }
        }

        public void Apply()
        {
            BindReferences();
            if (toggle == null || targetImage == null)
            {
                return;
            }

            targetImage.sprite = toggle.isOn ? onSprite : offSprite;
            targetImage.enabled = targetImage.sprite != null;
            toggle.targetGraphic = targetImage;
            if (toggle.graphic != null && toggle.graphic != targetImage)
            {
                toggle.graphic.gameObject.SetActive(false);
            }
            toggle.graphic = null;
        }

        private void OnToggleChanged(bool value)
        {
            Apply();
        }

        private void BindReferences()
        {
            if (toggle == null)
            {
                toggle = GetComponent<Toggle>();
            }
            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
            }
        }
    }
}
