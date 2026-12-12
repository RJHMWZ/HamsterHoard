using UnityEngine;
using UnityEngine.UI;

namespace HamsterHoard
{
    // One full-canvas layer for both orientations, independent of the board's safe area.
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class HoardSceneFade : Graphic
    {
        const float Duration = .55f;
        float elapsed = Duration;
        internal bool Running => elapsed < Duration;

        internal static HoardSceneFade Create(Transform canvas)
        {
            var layer = new GameObject("Bakery fade", typeof(RectTransform), typeof(HoardSceneFade));
            var fade = layer.GetComponent<HoardSceneFade>();
            RectTransform rect = fade.rectTransform;
            rect.SetParent(canvas, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return fade;
        }

        internal void Begin()
        {
            elapsed = 0;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            canvasRenderer.SetAlpha(1);
        }

        internal void Tick(float delta)
        {
            elapsed += delta;
            if (Running)
                canvasRenderer.SetAlpha(Mathf.SmoothStep(1, 0, elapsed / Duration));
            else
                gameObject.SetActive(false);
        }

        internal void Finish() => elapsed = Duration;

        void LateUpdate()
        {
            // On skip, block the same press even when EventSystem.Update runs after HoardGame.
            if (!Running) gameObject.SetActive(false);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = GetPixelAdjustedRect();
            var honey = new Color32(241, 166, 84, 255);
            var cocoa = new Color32(109, 48, 25, 255);
            mesh.AddVert(new Vector3(area.xMin, area.yMin), cocoa, Vector2.zero);
            mesh.AddVert(new Vector3(area.xMin, area.yMax), honey, Vector2.zero);
            mesh.AddVert(new Vector3(area.xMax, area.yMax), honey, Vector2.zero);
            mesh.AddVert(new Vector3(area.xMax, area.yMin), cocoa, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }
    }
}
