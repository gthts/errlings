using Errlings.Platform;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Kartenausschnitt eines Spielers: Mittelpunkt, sichtbare Breite und Drehung.</summary>
    public sealed class PlayerView
    {
        public const float MinSpan = 7f;
        public Vector3 Center;
        public float Span = 18f;
        public float Yaw;

        public void Clamp(int width, int height)
        {
            Center.x = Mathf.Clamp(Center.x, 0, width);
            Center.z = Mathf.Clamp(Center.z, 0, height);
            Center.y = 0.15f;
            Span = Mathf.Clamp(Span, MinSpan, width * 1.15f);
        }

        /// <summary>Kamera für das Spielen ohne Brille: nah flacher, weit steiler.</summary>
        public void ApplyTo(Camera camera)
        {
            float pitch = Mathf.Lerp(34f, 60f, Mathf.InverseLerp(MinSpan, 45f, Span));
            var rotation = Quaternion.Euler(pitch, Yaw, 0);
            camera.fieldOfView = 40f;
            float distance = Span * 0.5f / (Mathf.Tan(20f * Mathf.Deg2Rad) * Mathf.Max(1f, camera.aspect)) * 1.5f; // etwas Rand, damit die Meldungen am Brettrand sichtbar sind
            camera.transform.SetPositionAndRotation(Center - rotation * Vector3.forward * distance, rotation);
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 600f;
        }
    }

    /// <summary>Schnittpunkt eines Zeigestrahls mit dem Gelände.</summary>
    public static class Pointing
    {
        public static bool Ground(Ray ray, TerrainView terrain, out Vector3 hit)
        {
            hit = default;
            var top = new Plane(Vector3.up, new Vector3(0, 1.6f, 0));
            var sea = new Plane(Vector3.up, Vector3.zero);
            if (!sea.Raycast(ray, out float far)) return false;
            float from = top.Raycast(ray, out float t) ? t : 0f;
            for (int i = 0; i <= 40; i++)
            {
                var p = ray.GetPoint(Mathf.Lerp(from, far, i / 40f));
                if (p.y > terrain.HeightAt(p.x, p.z) + 0.01f && i < 40) continue;
                hit = p;
                hit.y = terrain.HeightAt(p.x, p.z);
                return true;
            }
            return false;
        }
    }
}
