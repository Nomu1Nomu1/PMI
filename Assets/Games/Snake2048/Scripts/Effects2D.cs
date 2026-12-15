using UnityEngine;

namespace Snake2048
{
    /// <summary>
    /// [Untuk apa] Menghasilkan efek partikel 2D secara prosedural (tanpa prefab) untuk momen makan, merge, dan benturan.
    /// [Untuk siapa] Dipanggil oleh LevelManager dan SnakeController setiap kali terjadi interaksi gameplay.
    /// [Caranya bagaimana] Membuat GameObject sementara berisi ParticleSystem + material lingkaran lembut buatan kode, memainkannya sekali, lalu menghancurkannya otomatis.
    /// </summary>
    public static class Effects2D
    {
        private static Material cachedParticleMat;

        /// <summary>
        /// [Untuk apa] Memunculkan ledakan partikel hijau-kuning dengan gravitasi saat ular memakan hewan.
        /// [Untuk siapa] Dipanggil oleh LevelManager.Eat().
        /// [Caranya bagaimana] Memanggil SpawnBurst() dengan 16 partikel, warna hijau-kuning, dan gravityModifier = 0.8f.
        /// </summary>
        public static void SpawnEat(Vector3 pos) =>
            SpawnBurst(pos, new Color(0.45f, 0.82f, 0.28f), new Color(1f, 0.92f, 0.45f), 16, 3.6f, 0.20f, 0.42f, 0.8f);

        /// <summary>
        /// [Untuk apa] Memunculkan ledakan partikel emas-putih tanpa gravitasi saat dua hewan bergabung (merge).
        /// [Untuk siapa] Dipanggil oleh LevelManager.SlideTiles() dan LevelManager.TryPushCrate() saat peti menutup lubang.
        /// [Caranya bagaimana] Memanggil SpawnBurst() dengan 18 partikel, warna emas-putih, dan kecepatan menyebar 4.2f.
        /// </summary>
        public static void SpawnMerge(Vector3 pos) =>
            SpawnBurst(pos, new Color(1f, 0.86f, 0.30f), Color.white, 18, 4.2f, 0.22f, 0.38f, 0f);

        /// <summary>
        /// [Untuk apa] Memunculkan percikan debu kecil ketika tile atau ular membentur rintangan/hewan yang tidak bisa dimakan.
        /// [Untuk siapa] Dipanggil oleh LevelManager.SlideTiles() dan SnakeController.TryMove().
        /// [Caranya bagaimana] Memanggil SpawnBurst() dengan 8 partikel kecil berwarna krem-cokelat berumur pendek.
        /// </summary>
        public static void SpawnBump(Vector3 pos) =>
            SpawnBurst(pos, new Color(0.92f, 0.86f, 0.72f), new Color(0.75f, 0.65f, 0.50f), 8, 2.2f, 0.14f, 0.24f, 0f);

        /// <summary>
        /// [Untuk apa] Fungsi inti pembuat ParticleSystem satu kali tembak (burst) di posisi dunia tertentu.
        /// [Untuk siapa] Dipanggil oleh preset SpawnEat, SpawnMerge, dan SpawnBump di dalam Effects2D.
        /// [Caranya bagaimana] Membuat GameObject baru, mengonfigurasi modul main/emission/shape/sizeOverLifetime secara kode, memasang material lingkaran ke ParticleSystemRenderer di layer S2048_Snake, lalu Destroy setelah selesai.
        /// </summary>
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

        /// <summary>
        /// [Untuk apa] Membuat dan menyimpan (cache) Material dengan tekstur lingkaran lembut 32x32 agar partikel berbentuk bulat, bukan kotak.
        /// [Untuk siapa] Dipanggil oleh Effects2D.SpawnBurst() untuk mengisi renderer.material.
        /// [Caranya bagaimana] Menggunakan shader Sprites/Default dan menggambar piksel Texture2D 32x32 dengan alpha falloff SmoothStep berdasarkan jarak dari titik tengah.
        /// </summary>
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
