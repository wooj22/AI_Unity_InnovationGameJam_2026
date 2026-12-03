using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightmareTeddy.Effects
{
    public sealed class DashAfterimage : MonoBehaviour
    {
        [SerializeField] private Material material;
        [SerializeField, Min(0.01f)] private float lifetime = 0.28f;
        [SerializeField, Min(0.05f)] private float spacing = 0.48f;

        private static readonly int ProgressId = Shader.PropertyToID("_Progress");

        private sealed class Ghost
        {
            public SpriteRenderer Renderer;
            public float Elapsed;
        }

        private readonly List<Ghost> active = new List<Ghost>(8);
        private readonly Stack<Ghost> pool = new Stack<Ghost>(8);
        private MaterialPropertyBlock properties;
        private Transform trailRoot;
        private Vector3 lastPosition;
        private bool wasDashing;

        public void Tick(SpriteRenderer source, bool dashing, float deltaTime)
        {
            if (!isActiveAndEnabled || material == null) return;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var ghost = active[i];
                ghost.Elapsed += deltaTime;
                if (ghost.Elapsed >= lifetime)
                {
                    Recycle(ghost);
                    active.RemoveAt(i);
                }
                else SetProgress(ghost);
            }

            if (dashing && source.sprite != null)
            {
                Vector3 position = source.transform.position;
                if (!wasDashing || (position - lastPosition).sqrMagnitude >= spacing * spacing)
                    Emit(source, position);
            }
            wasDashing = dashing;
        }

        private void Emit(SpriteRenderer source, Vector3 position)
        {
            if (trailRoot == null)
            {
                var root = new GameObject("Dash afterimages");
                SceneManager.MoveGameObjectToScene(root, gameObject.scene);
                trailRoot = root.transform;
                properties = new MaterialPropertyBlock();
            }

            var ghost = pool.Count > 0 ? pool.Pop() : CreateGhost();
            var renderer = ghost.Renderer;
            renderer.transform.SetPositionAndRotation(position, source.transform.rotation);
            renderer.transform.localScale = source.transform.lossyScale;
            renderer.gameObject.layer = source.gameObject.layer;
            renderer.sprite = source.sprite;
            renderer.flipX = source.flipX;
            renderer.flipY = source.flipY;
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = ActorDepth.OrderAt(transform.position.y) - 1;
            renderer.enabled = true;
            ghost.Elapsed = 0f;
            SetProgress(ghost);
            active.Add(ghost);
            lastPosition = position;
        }

        private Ghost CreateGhost()
        {
            var renderer = new GameObject("Dash ghost").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(trailRoot, false);
            renderer.sharedMaterial = material;
            return new Ghost { Renderer = renderer };
        }

        private void SetProgress(Ghost ghost)
        {
            properties.SetFloat(ProgressId, Mathf.Clamp01(ghost.Elapsed / lifetime));
            ghost.Renderer.SetPropertyBlock(properties);
        }

        private void Recycle(Ghost ghost)
        {
            if (ghost.Renderer == null) return;
            ghost.Renderer.enabled = false;
            pool.Push(ghost);
        }

        private void OnDisable()
        {
            foreach (var ghost in active) Recycle(ghost);
            active.Clear();
            wasDashing = false;
        }

        private void OnDestroy()
        {
            if (trailRoot != null) Destroy(trailRoot.gameObject);
        }
    }
}
