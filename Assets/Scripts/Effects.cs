using System.Collections.Generic;
using UnityEngine;

namespace GravityCourier
{
    /// Hạt sáng bắn ra và rung màn hình.
    public sealed class Effects : MonoBehaviour
    {
        class Spark
        {
            public SpriteRenderer Renderer;
            public Vector2 Velocity;
            public float Life, MaxLife, Size;
        }

        readonly List<Spark> sparks = new List<Spark>();
        Sprite sprite;
        Camera view;
        Vector3 home;
        float shake;

        public void Init(Sprite glow, Camera camera)
        {
            sprite = glow;
            view = camera;
            home = camera.transform.position;
        }

        public void SetSprite(Sprite particle) => sprite = particle;

        public void Burst(Vector2 at, Color color, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                var item = new GameObject("Spark");
                item.transform.position = at;
                var renderer = item.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = color;
                renderer.sortingOrder = 8;
                float life = Random.Range(0.35f, 0.9f);
                sparks.Add(new Spark
                {
                    Renderer = renderer,
                    Velocity = Random.insideUnitCircle * speed,
                    Life = life,
                    MaxLife = life,
                    Size = Random.Range(0.15f, 0.45f)
                });
            }
        }

        public void Shake(float amount) => shake = amount;

        public void Clear()
        {
            foreach (Spark spark in sparks) Destroy(spark.Renderer.gameObject);
            sparks.Clear();
            shake = 0f;
        }

        void Update()
        {
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark spark = sparks[i];
                spark.Life -= Time.deltaTime;
                if (spark.Life <= 0f)
                {
                    Destroy(spark.Renderer.gameObject);
                    sparks.RemoveAt(i);
                    continue;
                }
                float left = spark.Life / spark.MaxLife;
                spark.Velocity *= 1f - 2f * Time.deltaTime;
                spark.Renderer.transform.position += (Vector3)(spark.Velocity * Time.deltaTime);
                spark.Renderer.transform.localScale = Vector3.one * (spark.Size * left);
                Color color = spark.Renderer.color;
                color.a = left;
                spark.Renderer.color = color;
            }

            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime);
            view.transform.position = home + (Vector3)(Random.insideUnitCircle * shake);
        }
    }
}
