using UnityEngine;
using UnityEngine.UI;

namespace HamsterHoard
{
    public sealed class HoardUnitView : MonoBehaviour
    {
        public Image Body, Health;
        public RectTransform Foot => (RectTransform)transform;
        internal bool Airborne;
        internal Image JumpShadow;

        public void Show(Sprite sprite, Vector2 foot, float size, float footInset, float heightScale = 1)
        {
            gameObject.SetActive(sprite != null);
            if (!sprite) return;
            Foot.anchoredPosition = foot;
            Body.sprite = sprite;
            float height = size * sprite.rect.height / sprite.rect.width * heightScale;
            Body.rectTransform.sizeDelta = new Vector2(size, height);
            Rest = new Vector2(0, -footInset);
            Health.rectTransform.anchoredPosition = new Vector2(-17, height - footInset + 6);
        }

        public Vector2 Rest { get; private set; }

        public void Pose(Vector2 offset, Vector2 scale, float angle = 0)
        {
            RectTransform rect = Body.rectTransform;
            rect.anchoredPosition = Rest + offset;
            rect.localScale = new Vector3(scale.x, scale.y, 1);
            rect.localEulerAngles = Vector3.forward * angle;
        }
    }
}
