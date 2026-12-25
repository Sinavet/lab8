using UnityEngine;

[CreateAssetMenu(menuName = "Training Track/Track Settings")]
public sealed class TrackSettings : ScriptableObject
{
    [Min(.01f)] public float maximumSpeed = 5f;
    [Min(.01f)] public float acceleration = 15f;
    [Range(0f, 1f)] public float initialVolume = .7f;
    [Min(1)] public int particles = 12;
    [Min(.05f)] public float burstLifetime = .6f;
    [Min(0)] public int poolWarmup = 4;
    [Min(4)] public int poolMaxSize = 8;
}
