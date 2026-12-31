using Grow.Core;
using Grow.Plant;
using Grow.Roots;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grow.World
{
    public static class GardenPlantBuilder
    {
        public static PlantCore CreateWeedClump(Transform parent, Vector3 worldPosition)
        {
            worldPosition.y = 0f;
            GameObject weedObject = new("WeedClump");
            // Set world pose first, then parent while keeping world position (avoids stacking at origin).
            weedObject.transform.position = worldPosition;
            if (parent != null)
            {
                weedObject.transform.SetParent(parent, true);
            }

            weedObject.transform.position = worldPosition;

            PlantCore plant = weedObject.AddComponent<PlantCore>();
            plant.SetRole(PlantRole.Weed);

            RootNetwork network = weedObject.AddComponent<RootNetwork>();
            network.ConfigureForWeed();

            // Private GP wallet — half player start; never shares with player or other NPCs.
            NpcGrowthPoints weedGp = weedObject.AddComponent<NpcGrowthPoints>();
            weedGp.Initialize();

            weedObject.AddComponent<WeedAutoGrowth>();
            weedObject.AddComponent<WeedGrowthModifier>();
            weedObject.AddComponent<EnemyNutrientCollector>();
            weedObject.AddComponent<WeedSeedSpawner>();

            // Proper above-ground stem (not just a tiny fixed sprout) so weeds match rival visibility.
            GameObject aboveGround = new("AboveGround");
            aboveGround.transform.SetParent(weedObject.transform, false);
            aboveGround.transform.localPosition = Vector3.zero;

            GameObject stemObject = new("Stem");
            stemObject.transform.SetParent(aboveGround.transform, false);
            LineRenderer stemLine = stemObject.AddComponent<LineRenderer>();
            StemLineVisual.Configure(stemLine, worldSpace: true);
            StemGrowth stem = stemObject.AddComponent<StemGrowth>();
            // Scruffy green weed stalk.
            if (stemLine != null)
            {
                stemLine.startColor = new Color(0.32f, 0.55f, 0.2f, 1f);
                stemLine.endColor = new Color(0.42f, 0.68f, 0.28f, 1f);
            }

            WeedAboveGroundGrowth weedSurface = aboveGround.AddComponent<WeedAboveGroundGrowth>();
            weedSurface.Build();

            plant.ConfigureAboveGround(aboveGround.transform, stem);

            AboveGroundToggle weedToggle = weedObject.AddComponent<AboveGroundToggle>();
            weedToggle.Configure(aboveGround);
            network.BuildStartingRoots();

            weedObject.transform.position = worldPosition;
            aboveGround.transform.localPosition = Vector3.zero;
            aboveGround.transform.localRotation = Quaternion.identity;
            stemObject.transform.localPosition = Vector3.zero;
            stem.ResetAtSoil(pinLocalIdentity: true);

            Material rootMaterial = GrowStylizedMaterials.Root;
            network.ApplyStylizedRootMaterial(rootMaterial);

            return plant;
        }

        public static PlantCore CreateRival(
            Transform parent,
            Vector3 worldPosition,
            FlowerSpeciesDefinition species)
        {
            string label = species != null ? species.displayName : "Rival";
            worldPosition.y = 0f;
            GameObject rivalObject = new($"Rival_{label}");
            rivalObject.transform.position = worldPosition;
            if (parent != null)
            {
                rivalObject.transform.SetParent(parent, true);
            }

            rivalObject.transform.position = worldPosition;

            PlantCore plant = rivalObject.AddComponent<PlantCore>();
            plant.SetRole(PlantRole.Rival);

            RootNetwork network = rivalObject.AddComponent<RootNetwork>();
            network.ConfigureForRival();

            // Private GP wallet — half player start; root + stem splits both cost.
            NpcGrowthPoints rivalGp = rivalObject.AddComponent<NpcGrowthPoints>();
            rivalGp.Initialize();

            rivalObject.AddComponent<RivalAutoGrowth>();
            rivalObject.AddComponent<EnemyNutrientCollector>();

            // Stem host sits at soil line — never below ground.
            GameObject aboveGround = new("AboveGround");
            aboveGround.transform.SetParent(rivalObject.transform, false);
            aboveGround.transform.localPosition = Vector3.zero;
            aboveGround.transform.localRotation = Quaternion.identity;

            GameObject stemObject = new("Stem");
            stemObject.transform.SetParent(aboveGround.transform, false);
            stemObject.transform.localPosition = Vector3.zero;
            stemObject.transform.localRotation = Quaternion.identity;
            LineRenderer stemLine = stemObject.AddComponent<LineRenderer>();
            StemLineVisual.Configure(stemLine, worldSpace: true);

            StemGrowth stem = stemObject.AddComponent<StemGrowth>();
            RivalAboveGroundGrowth aboveGrowth = aboveGround.AddComponent<RivalAboveGroundGrowth>();
            aboveGrowth.Build(species);

            plant.ConfigureAboveGround(aboveGround.transform, stem);

            NpcPlantController npc = rivalObject.AddComponent<NpcPlantController>();
            npc.Initialize(species);

            PlantSupportCollapse support = rivalObject.AddComponent<PlantSupportCollapse>();
            support.Initialize(plant, species);

            AboveGroundToggle rivalToggle = rivalObject.AddComponent<AboveGroundToggle>();
            rivalToggle.Configure(aboveGround);

            // Build roots after hierarchy is fully parented so origin matches stem.
            network.BuildStartingRoots();

            // Final snap: roots + stem share this world position on the soil.
            rivalObject.transform.position = worldPosition;
            aboveGround.transform.localPosition = Vector3.zero;
            stemObject.transform.localPosition = Vector3.zero;
            stem.ResetAtSoil();

            Material rootMaterial = GrowStylizedMaterials.Root;
            network.ApplyStylizedRootMaterial(rootMaterial);

            return plant;
        }

        public static PlantCore CreatePlayerPlant(Transform parent, Vector3 worldPosition)
        {
            GameObject plantObject = new("Plant");
            plantObject.transform.SetParent(parent, false);
            plantObject.transform.position = worldPosition;

            RootNetwork network = plantObject.AddComponent<RootNetwork>();
            network.ConfigureForPlayer();
            PlantCore plant = plantObject.AddComponent<PlantCore>();
            plant.SetRole(PlantRole.Player);
            network.BuildStartingRoots();
            network.ApplyStylizedRootMaterial(GrowStylizedMaterials.Root);

            GameObject aboveGround = new("AboveGround");
            aboveGround.transform.SetParent(plantObject.transform, false);

            GameObject stemObject = new("Stem");
            stemObject.transform.SetParent(aboveGround.transform, false);
            LineRenderer stemLine = stemObject.AddComponent<LineRenderer>();
            StemLineVisual.Configure(stemLine, worldSpace: true);
            StemGrowth stemGrowth = stemObject.AddComponent<StemGrowth>();

            PlantShootGrowth shootGrowth = aboveGround.AddComponent<PlantShootGrowth>();
            shootGrowth.ConfigureForPlayer();

            AboveGroundToggle aboveToggle = plantObject.AddComponent<AboveGroundToggle>();
            aboveToggle.Configure(aboveGround);

            plant.ConfigureAboveGround(aboveGround.transform, stemGrowth);

            return plant;
        }

        public static PassiveGardenFlower CreatePassiveFlower(
            Transform parent,
            Vector3 worldPosition,
            FlowerSpeciesDefinition species)
        {
            GameObject flowerObject = new($"PassiveFlower_{species?.displayName ?? "Garden"}");
            flowerObject.transform.SetParent(parent, false);
            flowerObject.transform.position = worldPosition;

            PassiveGardenFlower flower = flowerObject.AddComponent<PassiveGardenFlower>();
            flower.Build(species);

            AboveGroundToggle flowerToggle = flowerObject.AddComponent<AboveGroundToggle>();
            flowerToggle.Configure(flowerObject);

            return flower;
        }

        static GameObject BuildWeedSurfaceSprout(Transform parent)
        {
            GameObject sprout = new("WeedSprout");
            sprout.transform.SetParent(parent, false);
            sprout.transform.localPosition = Vector3.zero;

            Color leaf = new(0.42f, 0.72f, 0.28f);
            Material weedMaterial = CreateWeedMaterial(leaf);
            Color stem = new(0.34f, 0.56f, 0.22f);
            // Cylinder is centered — place so base sits on soil (y=0), not half-buried.
            GrowPropFactory.SpawnPrimitive(
                PrimitiveType.Cylinder,
                "WeedStem",
                sprout.transform,
                CreateWeedMaterial(stem),
                new Vector3(0f, 0.1f, 0f),
                Quaternion.identity,
                new Vector3(0.04f, 0.1f, 0.04f));

            for (int i = 0; i < 3; i++)
            {
                float yaw = i * 120f;
                GameObject leafObj = GrowPropFactory.SpawnPrimitive(
                    PrimitiveType.Cube,
                    $"WeedLeaf_{i}",
                    sprout.transform,
                    weedMaterial,
                    new Vector3(0f, 0.14f + i * 0.01f, 0.03f),
                    Quaternion.Euler(32f, yaw, 0f),
                    new Vector3(0.07f, 0.02f, 0.14f));
            }

            return sprout;
        }

        static Material CreateWeedMaterial(Color color)
        {
            Material material = GrowShaderLibrary.CreateLitMaterial("WeedSprout");
            if (material == null)
            {
                return null;
            }

            material.SetColor("_BaseColor", color);
            material.SetColor("_EmissionColor", color * 0.14f);
            material.EnableKeyword("_EMISSION");
            material.SetFloat("_Smoothness", 0.03f);
            return material;
        }
    }
}