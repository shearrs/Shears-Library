using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;

namespace Shears.Shaders.Editor
{
    [NoAutoStaticsCleanup]
    public class OutlinePostProcessor : AssetPostprocessor
    {
        private static readonly List<MeshFilter> filters = new();
        private static readonly List<SkinnedMeshRenderer> renderers = new();
        private const string OUTLINE_LABEL = "Outline";

        public override uint GetVersion() => 4;

        private void OnPostprocessModel(GameObject gameObject)
        {
            var labels = AssetDatabase.GetLabels(assetImporter);

            if (!labels.Contains(OUTLINE_LABEL))
                return;

            gameObject.GetComponentsInChildren(filters);
            gameObject.GetComponentsInChildren(renderers);

            foreach (var filter in filters)
                SmoothMeshUV7(filter.sharedMesh);

            foreach (var renderer in renderers)
                SmoothMeshUV7(renderer.sharedMesh);
        }

        private void SmoothMeshUV7(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var tangents = mesh.tangents;

            if (vertices.Length == 0 || normals.Length != vertices.Length)
                return;

            if (tangents == null || tangents.Length != vertices.Length)
            {
                mesh.RecalculateTangents();
                tangents = mesh.tangents;
            }

            // Group all vertices that are in the same position.
            var groups = vertices
                .Select((vertex, index) => new KeyValuePair<Vector3, int>(vertex, index))
                .GroupBy(pair => pair.Key);

            var smoothNormals = new List<Vector3>(normals);

            foreach (var group in groups)
            {
                if (group.Count() == 1)
                    continue;

                var smoothNormal = Vector3.zero;

                foreach (var pair in group)
                    smoothNormal += normals[pair.Value];

                smoothNormal.Normalize();

                foreach (var pair in group)
                    smoothNormals[pair.Value] = smoothNormal;
            }

            var tangentSpaceNormals = new List<Vector3>(vertices.Length);

            for (int i = 0; i < vertices.Length; i++)
            {
                var normal = normals[i];
                var tangent = tangents[i];
                var crossTangent = new Vector3(tangent.x, tangent.y, tangent.z);
                var bitangent = Vector3.Cross(normal, tangent) * (tangent.w < 0.0f ? -1.0f : 1.0f);

                var smoothNormal = smoothNormals[i];
                var normalTS = new Vector3(
                    Vector3.Dot(smoothNormal, tangent),
                    Vector3.Dot(smoothNormal, bitangent),
                    Vector3.Dot(smoothNormal, normal)
                ).normalized;

                tangentSpaceNormals.Add(normalTS);
            }

            mesh.SetUVs(7, tangentSpaceNormals);
        }
    }
}
