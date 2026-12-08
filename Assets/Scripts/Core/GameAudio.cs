using System.Collections.Generic;
using UnityEngine;

namespace PrehistoricRoguelike.Core
{
    internal sealed class GameAudio : MonoBehaviour
    {
        private static GameAudio current;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private AudioSource effects;

        private void Awake()
        {
            current = this;
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            effects.spatialBlend = 0f;
            effects.volume = 0.55f;

            var ambience = gameObject.AddComponent<AudioSource>();
            ambience.playOnAwake = false;
            ambience.spatialBlend = 0f;
            ambience.loop = true;
            ambience.volume = 0.14f;
            ambience.clip = Load("Cave");
            if (ambience.clip != null)
                ambience.Play();
        }

        private void OnDestroy()
        {
            if (current == this)
                current = null;
        }

        internal static void Play(string cue, float volume = 1f)
        {
            if (current == null)
                return;

            AudioClip clip = current.Load(cue);
            if (clip != null)
                current.effects.PlayOneShot(clip, volume);
        }

        private AudioClip Load(string cue)
        {
            if (!clips.TryGetValue(cue, out AudioClip clip))
            {
                clip = Resources.Load<AudioClip>("Audio/" + cue);
                clips[cue] = clip;
            }
            return clip;
        }
    }
}
