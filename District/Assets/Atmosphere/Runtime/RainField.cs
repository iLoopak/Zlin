using UnityEngine;
using UnityEngine.Rendering;

namespace Zlin.Atmosphere
{
    [System.Serializable]
    public class RainSettings
    {
        [Tooltip("Drops in the box at full rain")] public int drops = 7000;
        [Tooltip("Size of the world-anchored drop box around the camera focus (m)")] public Vector3 box = new(64, 16, 64);
        [Tooltip("Shift of the box along the camera's ground direction, so the far edge of the view is covered (m)")] public float forwardOffset = 8;
        [Tooltip("Height above the gameplay surface the camera focus is projected onto (m); absolute in the lab")] public float focusHeight = 1.5f;
        [Tooltip("Fall speed (m/s)")] public float fallSpeed = 9.5f;
        [Tooltip("Streak length in the world (m)")] public float streakLength = 1.3f;
        [Tooltip("Streak width on screen (px)")] public float widthPixels = 1.25f;
        [Tooltip("Shortest streak on screen (px); drops falling straight away from the camera still read as dashes")] public float minimumPixels = 6;
        [Tooltip("Wind across x and z (m/s)")] public Vector2 wind = new(1.2f, .6f);
        [Tooltip("Peak streak opacity. Kept low so the road, crossings and player stay readable")] [Range(0, 1)] public float opacity = .22f;
        [Tooltip("Distance from the camera where streaks fade in (x→y) and out (z→w), m")] public Vector4 fade = new(10, 18, 62, 88);
        public int seed = 2106;
    }

    /// <summary>
    /// Owns the rain mesh and material. Drops are positioned on the GPU from a fixed seed and the animation
    /// time, so there is no per-frame CPU work, no particle state and nothing that can accumulate.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class RainField : MonoBehaviour
    {
        static readonly int CenterId = Shader.PropertyToID("_RainCenter"), BoxId = Shader.PropertyToID("_RainBox"),
            ShapeId = Shader.PropertyToID("_RainShape"), WindId = Shader.PropertyToID("_RainWind"),
            ColorId = Shader.PropertyToID("_RainColor"), FadeId = Shader.PropertyToID("_RainFade");

        public const string MeshName = "Atmosphere rain drops", MaterialName = "Atmosphere rain";

        Mesh mesh;
        Material material;
        MeshRenderer meshRenderer;
        int builtDrops = -1, builtSeed;

        public Renderer Renderer => meshRenderer;

        public static RainField Create(Transform parent)
        {
            var go = new GameObject("Rain field");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>();
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.enabled = false;
            var field = go.AddComponent<RainField>();
            field.meshRenderer = r;
            var shader = Resources.Load<Shader>("Atmosphere/RainStreaks");
            if (shader == null) Debug.LogError("Atmosphere: RainStreaks shader missing from Resources/Atmosphere");
            else field.material = new Material(shader) { name = MaterialName, hideFlags = HideFlags.DontSave };
            r.sharedMaterial = field.material;
            return field;
        }

        void Build(RainSettings s)
        {
            int n = Mathf.Clamp(s.drops, 0, 16000);
            if (mesh != null && n == builtDrops && s.seed == builtSeed) return;
            if (mesh == null) mesh = new Mesh { name = MeshName, hideFlags = HideFlags.DontSave };
            mesh.Clear();
            var random = new System.Random(s.seed);
            var seeds = new Vector3[n * 4];
            var corners = new Vector2[n * 4];
            var rnd = new Vector4[n * 4];
            var indices = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                var seed = new Vector3((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
                // y: share threshold, evenly spread so intensity maps linearly onto the visible drop count.
                var extra = new Vector4((float)random.NextDouble(), (i + .5f) / n, (float)random.NextDouble(), (float)random.NextDouble());
                for (int k = 0; k < 4; k++)
                {
                    seeds[i * 4 + k] = seed;
                    corners[i * 4 + k] = new Vector2(k < 2 ? 0 : 1, k == 0 || k == 3 ? -1 : 1);
                    rnd[i * 4 + k] = extra;
                }
                int v = i * 4, t = i * 6;
                indices[t] = v; indices[t + 1] = v + 1; indices[t + 2] = v + 2;
                indices[t + 3] = v; indices[t + 4] = v + 2; indices[t + 5] = v + 3;
            }
            // Shuffle the share thresholds so a partial intensity thins the rain evenly across the box.
            for (int i = n - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                float a = rnd[i * 4].y, b = rnd[j * 4].y;
                for (int k = 0; k < 4; k++) { rnd[i * 4 + k].y = b; rnd[j * 4 + k].y = a; }
            }
            mesh.indexFormat = n * 4 > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(seeds);
            mesh.SetUVs(0, corners);
            mesh.SetUVs(1, rnd);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);
            GetComponent<MeshFilter>().sharedMesh = mesh;
            builtDrops = n;
            builtSeed = s.seed;
        }

        /// <summary>Place the drop box in front of the camera and pass this frame's look to the shader.</summary>
        public void Apply(Camera cam, in AtmosphereLook look, RainSettings s, float time, float? surfaceHeight = null)
        {
            bool visible = look.rain > .001f && cam != null && material != null && s.drops > 0;
            meshRenderer.enabled = visible;
            if (!visible) return;
            Build(s);

            var t = cam.transform;
            Vector3 forward = t.forward, origin = t.position;
            // Shift both the forward projection and the volume. Merely
            // lifting the volume would still aim it well past a high terrace.
            float plane = (surfaceHeight ?? 0) + s.focusHeight;
            Vector3 focus = forward.y < -.05f ? origin + forward * ((plane - origin.y) / forward.y) : origin + forward * 40;
            var ground = new Vector3(forward.x, 0, forward.z);
            if (ground.sqrMagnitude > 1e-4f) focus += ground.normalized * s.forwardOffset;
            var center = new Vector3(focus.x, plane + s.box.y * .5f - 1, focus.z);
            transform.SetPositionAndRotation(center, Quaternion.identity);
            mesh.bounds = new Bounds(Vector3.zero, s.box);

            material.SetVector(CenterId, new Vector4(center.x, center.y, center.z, time));
            material.SetVector(BoxId, new Vector4(s.box.x, s.box.y, s.box.z, 1));
            material.SetVector(ShapeId, new Vector4(s.fallSpeed, s.streakLength, s.widthPixels, s.minimumPixels));
            material.SetVector(WindId, new Vector4(s.wind.x, 0, s.wind.y, 0));
            material.SetVector(ColorId, new Vector4(look.rainColor.x, look.rainColor.y, look.rainColor.z, look.rainOpacity));
            material.SetVector(FadeId, s.fade);
        }

        void OnDestroy()
        {
            Release(mesh);
            Release(material);
        }

        static void Release(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }
    }
}
