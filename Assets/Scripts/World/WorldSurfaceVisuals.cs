using Grow.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grow.World
{
    public class WorldSurfaceVisuals : MonoBehaviour
    {
        [Header("Ground (surface)")]
        [SerializeField] Color groundColor = new(0.46f, 0.3f, 0.14f);
        [SerializeField] Color groundSpecular = new(0.08f, 0.06f, 0.04f);

        [Header("Underground soil volume")]
        [SerializeField] Color undergroundColor = new(0.34f, 0.2f, 0.1f, 0.42f);
        [SerializeField] Color undergroundSpecular = new(0.05f, 0.03f, 0.02f);

        Material groundMaterial;
        Material undergroundMaterial;

        public Material GroundMaterial => groundMaterial;
        public Material UndergroundMaterial => undergroundMaterial;

        void Awake()
        {
            ApplyStylizedMaterials();
        }

        public void ApplyStylizedMaterials()
        {
            groundMaterial = GrowStylizedMaterials.Ground;
            undergroundMaterial = GrowStylizedMaterials.Underground;

            GrowGroundVisuals.ApplyToScene();

            if (groundMaterial != null)
            {
                ApplyMaterialToObject("Ground", groundMaterial);
            }

            if (undergroundMaterial != null)
            {
                ApplyMaterialToObject("UndergroundSoil", undergroundMaterial);
            }
        }

        public void ApplyToScene()
        {
            groundMaterial = CreateOpaqueLitMaterial(groundColor, groundSpecular);
            undergroundMaterial = CreateTransparentLitMaterial(undergroundColor, undergroundSpecular);

            if (groundMaterial != null)
            {
                ApplyMaterialToObject("Ground", groundMaterial);
            }

            if (undergroundMaterial != null)
            {
                ApplyMaterialToObject("UndergroundSoil", undergroundMaterial);
            }
        }

        static void ApplyMaterialToObject(string objectName, Material material)
        {
            GameObject target = GameObject.Find(objectName);
            if (target == null || material == null)
            {
                return;
            }

            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        static Material CreateOpaqueLitMaterial(Color baseColor, Color specularColor)
        {
            Material material = GrowShaderLibrary.CreateLitMaterial("GrowGround");
            if (material == null)
            {
                return null;
            }
            material.SetColor("_BaseColor", baseColor);
            material.SetColor("_SpecularColor", specularColor);
            material.SetFloat("_Smoothness", 0.12f);
            return material;
        }

        static Material CreateTransparentLitMaterial(Color baseColor, Color specularColor)
        {
            Material material = GrowShaderLibrary.CreateLitMaterial("GrowUndergroundSoil");
            if (material == null)
            {
                return null;
            }
            material.SetColor("_BaseColor", baseColor);
            material.SetColor("_SpecularColor", specularColor);
            material.SetFloat("_Smoothness", 0.05f);
            ConfigureTransparent(material);
            return material;
        }

        static void ConfigureTransparent(Material material)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
    }
}