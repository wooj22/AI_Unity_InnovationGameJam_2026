using NightmareTeddy.Core;
using UnityEngine;

namespace NightmareTeddy.Effects
{
    /// <summary>플레이어 사망 시 한 번 재생하는 솜 파편. 방이 바뀌면 함께 정리된다.</summary>
    public sealed class DeathCottonBurst : MonoBehaviour
    {
        [SerializeField] private Sprite[] sprites;
        [SerializeField, Min(1)] private int count = 24;
        [SerializeField] private Vector2 groundSpeed = new Vector2(3f, 6f);
        [SerializeField] private Vector2 liftSpeed = new Vector2(2f, 3f);
        [SerializeField, Min(0.01f)] private float gravity = 12f;
        [SerializeField, Range(0f, 1f)] private float bounce = 0.3f;
        [SerializeField, Min(0f)] private float spinSpeed = 720f;
        [SerializeField, Min(0f)] private float restTime = 1.5f;
        [SerializeField, Min(0.01f)] private float fadeTime = 0.5f;

        private struct Piece
        {
            public SpriteRenderer sprite;
            public Vector3 floor;
            public Vector2 velocity;
            public float height, lift, spin, rest;
            public bool bounced, landed;
        }

        private Piece[] pieces;

        public void Emit(Vector3 position, Material material)
        {
            if (pieces != null) return;
            if (sprites == null || sprites.Length == 0)
                sprites = Resources.LoadAll<Sprite>("TeddyDeath/fx_debris_cotton");
            if (sprites.Length == 0) return;
            var group = new GameObject("Death Cotton Burst");
            group.transform.SetParent(transform, false);
            pieces = new Piece[count];
            for (int i = 0; i < count; i++)
            {
                var sprite = new GameObject("Cotton").AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(group.transform, false);
                sprite.transform.position = position + Vector3.up * 0.3f;
                sprite.sprite = sprites[Random.Range(0, sprites.Length)];
                if (material != null) sprite.sharedMaterial = material;
                sprite.sortingLayerName = "Effects";

                float angle = Random.Range(0f, 2f * Mathf.PI);
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                pieces[i] = new Piece
                {
                    sprite = sprite,
                    floor = position,
                    velocity = Direction8.ToScreen(direction * Random.Range(groundSpeed.x, groundSpeed.y)),
                    height = 0.3f,
                    lift = Random.Range(liftSpeed.x, liftSpeed.y),
                    spin = Random.Range(-spinSpeed, spinSpeed)
                };
            }
        }

        private void Update()
        {
            if (pieces == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < pieces.Length; i++)
            {
                ref Piece piece = ref pieces[i];
                if (piece.landed)
                {
                    piece.rest += dt;
                    piece.sprite.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((piece.rest - restTime) / fadeTime));
                    continue;
                }

                piece.floor += (Vector3)piece.velocity * dt;
                piece.lift -= gravity * dt;
                piece.height += piece.lift * dt;
                if (piece.height <= 0f)
                {
                    piece.height = 0f;
                    if (piece.bounced)
                    {
                        piece.landed = true;
                        piece.sprite.sortingLayerName = "Decal";
                    }
                    else
                    {
                        piece.bounced = true;
                        piece.lift = -piece.lift * bounce;
                        piece.velocity *= bounce;
                    }
                }

                piece.sprite.transform.position = piece.floor + Vector3.up * piece.height;
                piece.sprite.transform.Rotate(0f, 0f, piece.spin * dt);
            }
        }
    }
}
