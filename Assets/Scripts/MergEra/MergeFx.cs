using UnityEngine;

namespace MergEra
{
    /// Spawns short-lived particle bursts on merge events. The system is created on
    /// demand and the GameObject self-destroys when the burst finishes.
    public static class MergeFx
    {
        public static void Burst(Vector3 worldPos, Color color, int count = 18, float speed = 6f, float lifetime = 0.55f)
        {
            // Create the GO disabled so AddComponent<ParticleSystem> doesn't auto-play
            // before we've configured it (Unity errors when main.duration is set on a running system).
            var go = new GameObject("MergeBurst");
            go.SetActive(false);
            go.transform.position = worldPos;

            var ps = go.AddComponent<ParticleSystem>();
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Sprites/Default"));
            renderer.sortingOrder = 30;

            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.1f;
            main.loop = false;
            main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.11f);
            main.startColor = color.With(0.85f);
            main.gravityModifier = 0.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.maxParticles = count + 10;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = gradient;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            var curve = new AnimationCurve();
            curve.AddKey(0f, 1f);
            curve.AddKey(1f, 0.2f);
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);

            go.SetActive(true);
            ps.Play();
        }
    }
}
