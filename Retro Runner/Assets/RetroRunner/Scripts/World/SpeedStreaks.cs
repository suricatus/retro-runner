using UnityEngine;

namespace RetroRunner.World
{
    /// <summary>
    /// Linhas de velocidade passando pelas laterais. Aparecem a partir de uma velocidade e
    /// ficam mais numerosas conforme o carro acelera.
    /// </summary>
    public sealed class SpeedStreaks : MonoBehaviour
    {
        const int Count = 28;
        const float StartSpeed01 = 0.4f;
        const float FarZ = 90f;
        const float NearZ = -8f;

        Transform[] streaks;
        System.Random random;

        public void Build(int seed = 99)
        {
            random = new System.Random(seed);
            var material = Placeholder.Glow(new Color(0.85f, 0.9f, 1f), 1.3f);
            streaks = new Transform[Count];
            for (int i = 0; i < Count; i++)
            {
                streaks[i] = Placeholder.Box("Streak", transform, Vector3.zero, new Vector3(0.03f, 0.03f, 5f), material);
                Respawn(streaks[i], Range(NearZ, FarZ));
            }
        }

        public void Animate(float speed01, bool boosting, float metersThisFrame)
        {
            float visible = Mathf.InverseLerp(StartSpeed01, 1f, speed01);
            if (boosting)
                visible = Mathf.Max(visible, 0.8f);
            int activeCount = Mathf.RoundToInt(visible * Count);

            for (int i = 0; i < Count; i++)
            {
                var streak = streaks[i];
                bool active = i < activeCount;
                if (streak.gameObject.activeSelf != active)
                    streak.gameObject.SetActive(active);
                if (!active)
                    continue;

                // Passam um pouco mais rápido que a estrada para destacar a velocidade.
                var position = streak.localPosition;
                position.z -= metersThisFrame * 1.6f;
                if (position.z < NearZ)
                    Respawn(streak, FarZ);
                else
                    streak.localPosition = position;
            }
        }

        void Respawn(Transform streak, float z)
        {
            float side = random.NextDouble() < 0.5 ? -1f : 1f;
            streak.localPosition = new Vector3(side * Range(2.5f, 7f), Range(0.4f, 4.5f), z);
        }

        float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
    }
}
