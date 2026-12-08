using System.Collections.Generic;
using UnityEngine;

namespace PaintRush
{
    public sealed class WarehouseSignage : MonoBehaviour
    {
        [SerializeField] private Shader depthTextShader;

        private readonly Dictionary<Font, Material> fontMaterials = new();
        private readonly Dictionary<Renderer, Material> originalMaterials = new();

        private void OnEnable()
        {
            if (depthTextShader == null)
                return;

            Font.textureRebuilt += UpdateAtlas;
            foreach (TextMesh sign in GetComponentsInChildren<TextMesh>(true))
            {
                Font font = sign.font;
                if (font == null)
                    continue;

                if (!fontMaterials.TryGetValue(font, out Material material))
                {
                    material = new Material(depthTextShader) { hideFlags = HideFlags.HideAndDontSave };
                    fontMaterials.Add(font, material);
                    UpdateAtlas(font);
                }

                Renderer renderer = sign.GetComponent<Renderer>();
                originalMaterials.Add(renderer, renderer.sharedMaterial);
                renderer.sharedMaterial = material;
            }
        }

        private void UpdateAtlas(Font font)
        {
            if (fontMaterials.TryGetValue(font, out Material material))
                material.mainTexture = font.material.mainTexture;
        }

        private void OnDisable()
        {
            Font.textureRebuilt -= UpdateAtlas;
            foreach (var original in originalMaterials)
            {
                if (original.Key != null)
                    original.Key.sharedMaterial = original.Value;
            }

            foreach (Material material in fontMaterials.Values)
                Destroy(material);

            originalMaterials.Clear();
            fontMaterials.Clear();
        }
    }
}
