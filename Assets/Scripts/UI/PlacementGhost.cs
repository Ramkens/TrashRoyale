using UnityEngine;
using TrashRoyale.Core;
using TrashRoyale.Match;
using TrashRoyale.Util;

namespace TrashRoyale.UI
{
    /// <summary>
    /// White see-through copy of what a card will spawn, following the finger.
    /// It has no combat components, so nothing in the match notices it.
    /// </summary>
    public class PlacementGhost : MonoBehaviour
    {
        Material _material;

        public float LabelHeight { get; private set; } = 1.4f;

        public static PlacementGhost Create(CardData card)
        {
            var ghost = new GameObject("PlacementGhost").AddComponent<PlacementGhost>();
            ghost.Build(card);
            return ghost;
        }

        void Build(CardData card)
        {
            if (card.Kind == CardKind.Spell) return;
            bool building = card.Kind == CardKind.Building;
            LabelHeight = building ? 2.6f : card.isAir ? 3.6f : 2.2f;

            var shader = Resources.Load<Shader>("Shaders/Silhouette");
            _material = new Material(shader != null ? shader : SafeShader.Sprite);
            _material.color = new Color(1f, 1f, 1f, 0.6f);

            int count = building ? 1 : Mathf.Max(1, card.spawnCount);
            for (int i = 0; i < count; i++)
            {
                var go = building ? ModelLoader.InstantiateBuilding(card) : ModelLoader.InstantiateUnit(card);
                var offset = Vector3.zero;
                if (count > 1)
                {
                    float ang = (i / (float)count) * Mathf.PI * 2f;
                    offset = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * card.spawnRadius;
                }
                if (card.isAir) offset += Vector3.up * 1.6f;
                go.transform.SetParent(transform, false);
                go.transform.localPosition = offset;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) Whiten(r, card.id == "nyancat");
            }
        }

        void Whiten(Renderer r, bool keepCutout)
        {
            var material = _material;
            if (keepCutout && r.sharedMaterial != null && r.sharedMaterial.mainTexture != null)
            {
                material = new Material(_material);
                material.mainTexture = r.sharedMaterial.mainTexture;
            }
            var list = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < list.Length; i++) list[i] = material;
            r.sharedMaterials = list;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public void Move(Vector3 ground, bool valid)
        {
            transform.position = new Vector3(ground.x, 0f, ground.z);
            if (_material != null)
                _material.color = valid ? new Color(1f, 1f, 1f, 0.6f) : new Color(1f, 0.3f, 0.3f, 0.5f);
        }
    }
}
