using System;
using System.Collections.Generic;
using UnityEngine;
using HorrorTag.Movement;

namespace HorrorTag.Horror
{
    [Serializable] public class SurfaceClipSet { public SurfaceType type; public AudioClip[] clips; }

    /// One per scene. Plays hand-slap/footstep sounds from a small pool of 3D audio sources.
    /// Fill 'sets' with a few clips per surface type (Default is the fallback). No clips = silence, no errors.
    /// For best VR sound, enable the Meta XR Audio Spatializer in Project Settings > Audio.
    public class SurfaceAudio : MonoBehaviour
    {
        static SurfaceAudio instance;
        public SurfaceClipSet[] sets;
        public int poolSize = 8;
        public float baseVolume = 0.8f;

        AudioSource[] pool; int next;
        Dictionary<SurfaceType, AudioClip[]> map = new Dictionary<SurfaceType, AudioClip[]>();

        void Awake()
        {
            instance = this;
            foreach (var s in sets) map[s.type] = s.clips;
            pool = new AudioSource[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("SurfaceAudio" + i);
                go.transform.SetParent(transform, false);
                var a = go.AddComponent<AudioSource>();
                a.spatialBlend = 1f; a.spatialize = true; a.minDistance = 1f; a.maxDistance = 30f;
                a.rolloffMode = AudioRolloffMode.Linear; a.playOnAwake = false;
                pool[i] = a;
            }
        }

        void OnDestroy() { if (instance == this) instance = null; }

        public static void Play(SurfaceType type, Vector3 pos, float volume = 1f)
        {
            if (instance == null) return;
            AudioClip[] clips;
            if (!instance.map.TryGetValue(type, out clips) || clips == null || clips.Length == 0)
                if (!instance.map.TryGetValue(SurfaceType.Default, out clips) || clips == null || clips.Length == 0) return;
            var a = instance.pool[instance.next]; instance.next = (instance.next + 1) % instance.pool.Length;
            a.transform.position = pos;
            a.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
            a.PlayOneShot(clips[UnityEngine.Random.Range(0, clips.Length)], instance.baseVolume * volume);
        }
    }
}
