using UnityEngine;
using UnityEngine.Audio;

namespace BayBay
{
    public sealed class SoundBank : ScriptableObject
    {
        public AudioMixer mixer;
        public AudioClip[] clips;
        [Range(0,1)] public float music=.32f, engines=.38f, effects=.68f, interfaceGain=.55f;
    }
}
