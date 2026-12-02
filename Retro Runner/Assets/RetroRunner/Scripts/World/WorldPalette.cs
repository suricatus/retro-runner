using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>
    /// Cores do cenário provisório (entardecer). Na fase de cenários, cada cenário e cada
    /// horário (dia/noite) terá a sua paleta.
    /// </summary>
    public sealed class WorldPalette
    {
        public Color sky;
        public Color ambient;
        public Color sun;
        public float sunIntensity;
        public float fogStart;
        public float fogEnd;
        public Color asphalt;
        public Color laneMarking;
        public Color sidewalk;
        public Color lampPost;
        public Color lampLight;
        public Color[] buildings;
        public Color[] windowLights;

        public static WorldPalette Dusk => new WorldPalette
        {
            sky = new Color(0.22f, 0.08f, 0.27f),
            ambient = new Color(0.38f, 0.28f, 0.48f),
            sun = new Color(1f, 0.62f, 0.45f),
            sunIntensity = 1.1f,
            fogStart = 50f,
            fogEnd = 270f, // antes do fim da estrada (~288 m), para os trechos reciclados surgirem já na névoa
            asphalt = new Color(0.07f, 0.06f, 0.09f),
            laneMarking = new Color(1f, 0.85f, 0.55f),
            sidewalk = new Color(0.22f, 0.18f, 0.27f),
            lampPost = new Color(0.12f, 0.1f, 0.15f),
            lampLight = new Color(1f, 0.75f, 0.45f),
            buildings = new[]
            {
                new Color(0.16f, 0.11f, 0.24f),
                new Color(0.2f, 0.13f, 0.3f),
                new Color(0.11f, 0.1f, 0.19f),
                new Color(0.25f, 0.15f, 0.32f),
            },
            windowLights = new[]
            {
                new Color(0.1f, 0.9f, 1f),
                new Color(1f, 0.25f, 0.75f),
                new Color(1f, 0.78f, 0.35f),
            },
        };
    }
}
