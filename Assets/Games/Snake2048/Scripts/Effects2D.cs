using UnityEngine;

namespace Snake2048
{
    public static class Effects2D
    {
        private static Material cachedParticleMat;

        public static void SpawnEat(Vector3 pos) =>
            SpawnBurst(pos, new Color(0.45f, 0.82f, 0.28f), new Color(1f, 0.92f, 0.45f), 16, 3.6f, 0.20f, 0.42f, 0.8f);

        public static void SpawnMerge(Vector3 pos) =>
            SpawnBurst(pos, new Color(1f, 0.86f, 0.30f), Color.white, 18, 4.2f, 0.22f, 0.38f, 0f);

        public static void SpawnBump(Vector3 pos) =>
            SpawnBurst(pos, new Color(0.92f, 0.86f, 0.72f), new Color(0.75f, 0.65f, 0.50f), 8, 2.2f, 0.14f, 0.24f, 0f);

        public static void SpawnBurst(
            Vector3 pos,
            Color colorA,
            Color colorB,
            int count,
            float speed,
            float size,
            float lifetime,
            float gravity)
        {
            var go = new GameObject("ParticleBurst");
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.1f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = true;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            var curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sortingLayerName = "S2048_Snake";
                renderer.sortingOrder = 5;
                renderer.material = GetParticleMaterial();
            }

            ps.Play();
            Object.Destroy(go, lifetime + 0.25f);
        }

        private static Material GetParticleMaterial()
        {
            if (cachedParticleMat != null) return cachedParticleMat;

            Shader shader = Shader.Find("Sprites/Default");
            cachedParticleMat = shader != null ? new Material(shader) : new Material(Shader.Find("Particles/Standard Unlit"));

            // Create a soft 32x32 circle texture so particles are round, not squares
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x - 15.5f) / 14.5f;
                    float dy = (y - 15.5f) / 14.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - Mathf.SmoothStep(0.75f, 1f, dist));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            cachedParticleMat.mainTexture = tex;
            return cachedParticleMat;
        }
    }
}
