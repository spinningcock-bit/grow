using UnityEngine;

namespace Grow.UI
{
    /// <summary>
    /// Short, well-known garden / flower dad jokes for celebration toasts.
    /// </summary>
    public static class GardenPunLibrary
    {
        static readonly string[] Puns =
        {
            "Lettuce turnip the beet!",
            "I'm rooting for you!",
            "What a re-leaf!",
            "You're growing on me.",
            "Don't stop be-leafing!",
            "Fern-tastic work!",
            "Soil-mate goals.",
            "Thistle be fun!",
            "Aloe you vera much.",
            "You're mint to grow.",
            "Peas and quiet… then boom—growth!",
            "That's plan-tastic!",
            "Weed it and reap!",
            "Just keep dill-igent.",
            "You're one in a melon.",
            "How vine of you!",
            "Don't leaf me hanging!",
            "I'm totally un-be-leaf-able.",
            "Time to take root!",
            "Sprout of this world!",
            "Bloom where you're planted.",
            "What a blooming good idea!",
            "You grow, girl—er, plant!",
            "Keep calm and garden on.",
            "Soil good, so far!",
            "It's thyme to grow!",
            "That was un-beet-able!",
            "Moss definitely impressive.",
            "You're a cut above the rest (of the turf).",
            "Seed you later—oh wait, you stayed!",
        };

        static int lastIndex = -1;

        public static string Next()
        {
            if (Puns.Length == 0)
            {
                return "You're growing on me.";
            }

            if (Puns.Length == 1)
            {
                return Puns[0];
            }

            int index = Random.Range(0, Puns.Length);
            // Avoid immediate repeats.
            if (index == lastIndex)
            {
                index = (index + 1 + Random.Range(0, Puns.Length - 1)) % Puns.Length;
            }

            lastIndex = index;
            return Puns[index];
        }
    }
}
