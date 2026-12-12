using System;
using System.Collections.Generic;
using UnityEngine;

namespace Zlin.Atmosphere
{
    /// <summary>
    /// A covered room that rain must never enter, bound to the scene by name only (module-owned binding,
    /// no change to the room's own code). While the room's roof is cut away for the camera the shelter
    /// reaches up to the sky, so drops falling above the open room are dropped as well.
    /// </summary>
    [Serializable]
    public class Shelter
    {
        public string name = "Room";
        [Tooltip("World-space lower corner, including walls")] public Vector3 min;
        [Tooltip("World-space upper corner, at the top of the roof")] public Vector3 max;
        [Tooltip("GameObject name of a renderer whose material _Opacity cuts the roof away (optional)")] public string roofObject;

        [NonSerialized] Renderer roof;
        [NonSerialized] int nextSearchFrame;

        /// <summary>Kavárna Ranní: District.cafeRoom (-19.7…-4.7, 39.85…48.85) plus wall thickness, floor 2.4 m, roof top 7.73 m.</summary>
        public static Shelter Cafe() => new()
        {
            name = "Kavárna Ranní",
            min = new Vector3(-19.84f, 1.9f, 39.71f),
            max = new Vector3(-4.56f, 7.8f, 48.99f),
            roofObject = "Removable roof",
        };

        /// <summary>0 with the roof in place, 1 while it is fully cut away.</summary>
        public float OpenSky()
        {
            if (string.IsNullOrEmpty(roofObject)) return 0;
            if (roof == null && Time.frameCount >= nextSearchFrame)
            {
                var go = GameObject.Find(roofObject);
                roof = go != null ? go.GetComponent<Renderer>() : null;
                nextSearchFrame = Time.frameCount + 30;
            }
            if (roof == null) return 0;
            if (!roof.enabled || !roof.gameObject.activeInHierarchy) return 1;
            var m = roof.sharedMaterial;
            return m != null && m.HasProperty(OpacityId) ? 1 - Mathf.Clamp01(m.GetFloat(OpacityId)) : 0;
        }

        static readonly int OpacityId = Shader.PropertyToID("_Opacity");

        public Vector3 EffectiveMax => max + Vector3.up * (OpenSky() * 1000);

        public bool Contains(Vector3 p)
        {
            var top = EffectiveMax;
            return p.x > min.x && p.y > min.y && p.z > min.z && p.x < top.x && p.y < top.y && p.z < top.z;
        }
    }

    /// <summary>Global shader properties of the atmosphere hooks (Atmosphere/Shaders/AtmosphereHooks.hlsl).</summary>
    static class AtmosphereShader
    {
        public const int MaxShelters = 4;
        const string Keyword = "ZLIN_ATMOSPHERE";
        static readonly int Ambient = Shader.PropertyToID("_AtmoAmbient"),
            Key = Shader.PropertyToID("_AtmoKey"), Haze = Shader.PropertyToID("_AtmoHaze"), Sky = Shader.PropertyToID("_AtmoSky"),
            Lights = Shader.PropertyToID("_AtmoLights"), Weather = Shader.PropertyToID("_AtmoWeather"),
            ShelterMin = Shader.PropertyToID("_AtmoShelterMin"), ShelterMax = Shader.PropertyToID("_AtmoShelterMax"),
            ShelterCount = Shader.PropertyToID("_AtmoShelterCount");

        static readonly Vector4[] mins = new Vector4[MaxShelters], maxs = new Vector4[MaxShelters];

        static Vector4 V(Vector3 v, float w) => new(v.x, v.y, v.z, w);

        public static void Push(in AtmosphereLook look, float rainTime, IReadOnlyList<Shelter> shelters)
        {
            int count = 0;
            if (shelters != null)
                for (int i = 0; i < shelters.Count && count < MaxShelters; i++)
                {
                    if (shelters[i] == null) continue;
                    mins[count] = shelters[i].min;
                    maxs[count] = shelters[i].EffectiveMax;
                    count++;
                }
            for (int i = count; i < MaxShelters; i++) mins[i] = maxs[i] = Vector4.zero;
            Shader.SetGlobalVectorArray(ShelterMin, mins);
            Shader.SetGlobalVectorArray(ShelterMax, maxs);
            Shader.SetGlobalFloat(ShelterCount, count);

            Shader.SetGlobalVector(Ambient, V(look.ambient, 0));
            Shader.SetGlobalVector(Key, V(look.key, 0));
            Shader.SetGlobalVector(Haze, V(look.haze, look.hazeAmount));
            Shader.SetGlobalVector(Sky, V(look.skyTint, look.skyScale));
            Shader.SetGlobalVector(Lights, new Vector4(look.lamps, look.windows, look.vehicles, look.entrances));
            Shader.SetGlobalVector(Weather, new Vector4(look.rain, look.wetness, rainTime, look.hazeStart));
            Shader.EnableKeyword(Keyword);
        }

        /// <summary>Hand the District shaders back their original constants.</summary>
        public static void Clear()
        {
            Shader.DisableKeyword(Keyword);
            Shader.SetGlobalFloat(ShelterCount, 0);
            Shader.SetGlobalVector(Weather, Vector4.zero);
            Shader.SetGlobalVector(Lights, Vector4.zero);
        }
    }
}
