using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Sound (tools/audio/render.py makes every clip; no recorded samples): a soft tap on buttons, little rewards
    // (stars, presents, level-ups, snips, the camera, bath bubbles, a chime for a moment), cartoon pet voices when a pet
    // enjoys care, and two gentle music loops (a music-box lullaby; a cosy loop in pet rooms). One speaker button on
    // Home turns it all on or off, remembered on this device.
    public sealed partial class NurseryPreview
    {
        private const string SoundKey = "BAIby.SoundOff";
        private const float EffectsVolume = 0.55f;
        private const float MusicVolume = 0.22f;
        private static NurseryPreview soundOwner;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private AudioSource effects;
        private AudioSource music;
        private bool soundOff;
        private bool soundLoaded;
        private float lastTap = -1;

        // Any button press (wired in ActionButton and IconButton) plays the tap.
        private static void Clicked() => soundOwner?.PlaySound("tap", 0.5f, true);

        private static void Sfx(string name, float volume = 1) => soundOwner?.PlaySound(name, volume);

        private void EnsureSound()
        {
            if (soundLoaded)
                return;
            soundLoaded = true;
            soundOwner = this;
            try
            {
                soundOff = PlayerPrefs.GetInt(SoundKey, 0) == 1;
            }
            catch
            {
                soundOff = false;
            }

            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = MusicVolume;
        }

        private AudioClip Clip(string name)
        {
            if (!clips.TryGetValue(name, out var clip))
            {
                clip = Resources.Load<AudioClip>("BAIby/Audio/" + name);
                clips[name] = clip;
            }

            return clip;
        }

        private void PlaySound(string name, float volume = 1, bool tap = false)
        {
            EnsureSound();
            if (soundOff)
                return;
            // Taps in quick succession (a double press) play once.
            if (tap)
            {
                if (Time.unscaledTime - lastTap < 0.05f)
                    return;
                lastTap = Time.unscaledTime;
            }

            var clip = Clip(name);
            if (clip != null)
                effects.PlayOneShot(clip, EffectsVolume * volume);
        }

        // A pet's little voice when it enjoyed care.
        private void PetVoice(Species species) =>
            PlaySound(species == Species.Cat ? "pet_cat" : species == Species.Dog ? "pet_dog" : "pet_small", 0.8f);

        // Each frame: the music follows the screen (pet rooms have their own loop).
        private void UpdateMusic()
        {
            EnsureSound();
            if (soundOff)
            {
                if (music.isPlaying)
                    music.Stop();
                return;
            }

            var wanted = Clip(view == HouseholdView.PetRoom || view == HouseholdView.BigHouse ? "music_pets" : "music_nursery");
            if (wanted == null)
                return;
            if (music.clip != wanted)
            {
                music.clip = wanted;
                music.Play();
            }
            else if (!music.isPlaying)
            {
                music.Play();
            }
        }

        // A switch in the grown-ups' settings.
        private void ToggleSound()
        {
            EnsureSound();
            soundOff = !soundOff;
            try
            {
                PlayerPrefs.SetInt(SoundKey, soundOff ? 1 : 0);
                PlayerPrefs.Save();
            }
            catch
            {
                // Remembered for this visit only.
            }

            settings?.ShowSound(soundOff);
            if (!soundOff)
                PlaySound("chime", 0.7f);
            ShowTopHint(soundOff ? "Sound off" : "Sound on", "Speaker", 2);
        }

        private bool SoundOff
        {
            get
            {
                EnsureSound();
                return soundOff;
            }
        }
    }
}
