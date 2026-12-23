using System.Collections.Generic;
using UnityEngine;

namespace PenaltyShootout
{
    // Lightweight GPU-instanced crowd: no per-spectator GameObjects or Update() calls,
    // matrices are batched (<=1023 per draw call) and animated in one loop.
    public class CrowdManager : MonoBehaviour
    {
        public Mesh spectatorMesh;
        public Material spectatorMaterial;
        public int rows = 8;
        public int columns = 60;
        public float spacing = 0.55f;
        public float rowRise = 0.4f;
        public float rowDepth = 0.35f;
        public Vector3 origin = Vector3.zero;

        private readonly List<Matrix4x4[]> _batches = new List<Matrix4x4[]>();
        private float[] _bobSeeds;

        private void Start()
        {
            BuildCrowd();
        }

        public void BuildCrowd()
        {
            _batches.Clear();
            int total = rows * columns;
            var matrices = new List<Matrix4x4>(total);
            _bobSeeds = new float[total];

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    Vector3 pos = origin + new Vector3((c - columns / 2f) * spacing, r * rowRise, r * rowDepth);
                    Vector3 scale = Vector3.one * Random.Range(0.85f, 1.15f);
                    matrices.Add(Matrix4x4.TRS(pos, Quaternion.identity, scale));
                    _bobSeeds[r * columns + c] = Random.Range(0f, Mathf.PI * 2f);
                }
            }

            for (int i = 0; i < matrices.Count; i += 1023)
            {
                int count = Mathf.Min(1023, matrices.Count - i);
                _batches.Add(matrices.GetRange(i, count).ToArray());
            }
        }

        private void Update()
        {
            if (spectatorMesh == null || spectatorMaterial == null || _batches.Count == 0) return;

            float t = Time.time;
            int offset = 0;
            for (int b = 0; b < _batches.Count; b++)
            {
                var batch = _batches[b];
                for (int i = 0; i < batch.Length; i++)
                {
                    Matrix4x4 m = batch[i];
                    float bob = Mathf.Sin(t * 2f + _bobSeeds[offset + i]) * 0.05f;
                    Vector4 col3 = m.GetColumn(3);
                    col3.y += bob;
                    m.SetColumn(3, col3);
                    batch[i] = m;
                }
                Graphics.DrawMeshInstanced(spectatorMesh, 0, spectatorMaterial, batch);
                offset += batch.Length;
            }
        }
    }
}
