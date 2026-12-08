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
        bool mirrored;

        public void Show(Sprite sprite, Vector2 foot, float size, float footInset)
        {
            gameObject.SetActive(sprite != null);
            if (!sprite) return;
            Foot.anchoredPosition = foot;
            Body.sprite = sprite;
            float height = size * sprite.rect.height / sprite.rect.width;
            Body.rectTransform.sizeDelta = new Vector2(size, height);
            Rest = new Vector2(0, -footInset);
            Health.rectTransform.anchoredPosition = new Vector2(-17, height - footInset + 6);
        }

        public Vector2 Rest { get; private set; }

        internal void SetMirrored(bool value)
        {
            mirrored = value;
            RectTransform rect = Body.rectTransform;
            Vector3 scale = rect.localScale;
            scale.x = Mathf.Abs(scale.x) * (mirrored ? -1 : 1);
            rect.localScale = scale;
        }

        public void Pose(Vector2 offset, Vector2 scale, float angle = 0)
        {
            RectTransform rect = Body.rectTransform;
            rect.anchoredPosition = Rest + offset;
            rect.localScale = new Vector3(mirrored ? -scale.x : scale.x, scale.y, 1);
            rect.localEulerAngles = Vector3.forward * angle;
        }
    }
}
