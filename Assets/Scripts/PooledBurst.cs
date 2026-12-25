using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public sealed class PooledBurst : MonoBehaviour
{
    private ParticleSystem particles;
    private BurstPool owner;
    private bool leased;
    private bool pooled;
    private float remaining;

    public void Configure(BurstPool pool, TrackSettings settings, Material material)
    {
        owner = pool;
        particles = GetComponent<ParticleSystem>();
        var playback = particles.main;
        playback.playOnAwake = false;
        playback.loop = false;
        playback.duration = settings.burstLifetime;
        playback.startLifetime = settings.burstLifetime;
        playback.startSpeed = new ParticleSystem.MinMaxCurve(1.3f, 3f);
        playback.startSize = new ParticleSystem.MinMaxCurve(.09f, .22f);
        playback.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, .4f, .12f), new Color(1f, .94f, .34f));
        playback.gravityModifier = .12f;
        playback.maxParticles = settings.particles;
        playback.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = particles.emission;
        emission.enabled = false;
        var shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = .1f;
        var particleRenderer = GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = material;
    }

    public void PlayAt(Vector3 position, bool fromPool, float lifetime, int count)
    {
        transform.position = position;
        pooled = fromPool;
        remaining = lifetime;
        leased = true;
        gameObject.SetActive(true);
        particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        particles.Play(false);
        particles.Emit(count);
    }

    private void Update()
    {
        if (!leased)
            return;
        remaining -= Time.deltaTime;
        if (remaining > 0f)
            return;
        leased = false;
        owner.Complete(this, pooled);
    }

    public void ResetForPool()
    {
        leased = false;
        particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        gameObject.SetActive(false);
    }
}
