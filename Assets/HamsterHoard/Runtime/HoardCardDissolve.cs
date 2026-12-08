using UnityEngine;
using UnityEngine.UI;

namespace HamsterHoard
{
    // Give every layer of a card the same coordinates without changing its sprite or font UVs.
    internal sealed class HoardCardDissolve : BaseMeshEffect
    {
        RectTransform card;
        Material normalMaterial;

        internal void Show(RectTransform cardRect, Material dissolveMaterial)
        {
            normalMaterial = graphic.material;
            card = cardRect;
            graphic.material = dissolveMaterial;
            enabled = true;
            graphic.SetVerticesDirty();
        }

        internal void Clear()
        {
            if (!card) return;
            graphic.material = normalMaterial;
            enabled = false;
            card = null;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || !card) return;
            Rect bounds = card.rect;
            Matrix4x4 toCard = card.worldToLocalMatrix * transform.localToWorldMatrix;
            var vertex = new UIVertex();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                Vector3 local = toCard.MultiplyPoint3x4(vertex.position);
                vertex.uv1 = new Vector4((local.x - bounds.xMin) / bounds.width,
                    (local.y - bounds.yMin) / bounds.height, 0, 0);
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
