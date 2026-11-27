using System;
using UnityEngine;

public enum SoundCue
{
    Step,
    Dodge,
    BatSwing,
    Hit,
    Shot,
    Empty,
    Reload,
    Pickup,
    Heal,
    Zombie,
    Radio,
    Evacuation,
    Desperate,
    Defeat,
    Victory,
    Ambience
}

[RequireComponent(typeof(AudioSource))]
public class DeadSeasonAudio : MonoBehaviour
{
    const int SampleRate = 22050;
    AudioSource effects;
    AudioSource ambience;
    AudioClip[] clips;

    void Awake()
    {
        effects = GetComponent<AudioSource>();
        effects.playOnAwake = false;
        ambience = gameObject.AddComponent<AudioSource>();
        ambience.playOnAwake = false;
        ambience.loop = true;
        ambience.volume = .22f;

        int cueCount = Enum.GetValues(typeof(SoundCue)).Length;
        clips = new AudioClip[cueCount];
        for (int i = 0; i < cueCount; i++)
        {
            float[] samples = Render((SoundCue)i);
            clips[i] = AudioClip.Create(((SoundCue)i).ToString(), samples.Length, 1, SampleRate, false);
            clips[i].SetData(samples, 0);
        }

        ambience.clip = clips[(int)SoundCue.Ambience];
        ambience.Play();
    }

    public void Play(SoundCue cue, float volume = 1f)
    {
        effects.PlayOneShot(clips[(int)cue], volume);
    }

    public void Finish(bool victory)
    {
        ambience.Stop();
        effects.Stop();
        Play(victory ? SoundCue.Victory : SoundCue.Defeat);
    }

    void OnDestroy()
    {
        if (clips == null) return;
        if (effects != null) effects.Stop();
        if (ambience != null) ambience.Stop();
        foreach (AudioClip clip in clips) Destroy(clip);
    }

    // Original synthesized sounds stored as short, reusable mono clips.
    internal static float[] Render(SoundCue cue)
    {
        double duration = cue switch
        {
            SoundCue.Step => .14,
            SoundCue.Dodge => .23,
            SoundCue.BatSwing => .24,
            SoundCue.Hit => .23,
            SoundCue.Shot => .40,
            SoundCue.Empty => .10,
            SoundCue.Reload => .37,
            SoundCue.Pickup => .24,
            SoundCue.Heal => .49,
            SoundCue.Zombie => .49,
            SoundCue.Radio => .62,
            SoundCue.Evacuation => 1.8,
            SoundCue.Desperate => .50,
            SoundCue.Defeat => .95,
            SoundCue.Victory => 1.25,
            SoundCue.Ambience => 8,
            _ => throw new ArgumentOutOfRangeException(nameof(cue))
        };

        var samples = new float[(int)(SampleRate * duration)];
        var noise = new System.Random(4821 + (int)cue);
        double filteredNoise = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            double t = (double)i / SampleRate;
            double white = noise.NextDouble() * 2 - 1;
            filteredNoise += .06 * (white - filteredNoise);
            double signal = cue switch
            {
                SoundCue.Step => (.45 * filteredNoise + .12 * Tone(64, t)) * Pulse(t, .008, 30),
                SoundCue.Dodge => .64 * filteredNoise * Pulse(t, .055, 12),
                SoundCue.BatSwing => (.72 * filteredNoise + .08 * Glide(190, -480, t)) * Pulse(t, .045, 17),
                SoundCue.Hit => (.57 * filteredNoise + .28 * Glide(96, -190, t)) * Pulse(t, .006, 18),
                SoundCue.Shot => (.68 * white + .28 * Glide(117, -210, t)) * Pulse(t, .003, 13),
                SoundCue.Empty => Click(t, white, 1550) * .23,
                SoundCue.Reload => .28 * (Click(t, white, 590) + Click(t - .11, white, 950) + Click(t - .25, white, 1360)),
                SoundCue.Pickup => .16 * (Note(t, 560) + Note(t - .075, 840)),
                SoundCue.Heal => .13 * (Note(t, 392) + Note(t - .10, 494) + Note(t - .20, 659)),
                SoundCue.Zombie => (.14 * Glide(78, -44, t) * (1 + Tone(18, t) * .65) + .63 * filteredNoise) * Pulse(t, .085, 6),
                SoundCue.Radio => .22 * (white * Pulse(t, .016, 28) + Note(t - .07, 730) + Note(t - .26, 510)),
                SoundCue.Evacuation => (.17 * Tone(35, t) + .55 * filteredNoise) * (.5 + .5 * Tone(12, t)) * Pulse(t, .24, 1.4),
                SoundCue.Desperate => .28 * (Note(t, 130) + Note(t - .12, 196)),
                SoundCue.Defeat => .21 * (Note(t, 220) + Note(t - .17, 165) + Note(t - .34, 110)),
                SoundCue.Victory => .14 * (Note(t, 330) + Note(t - .14, 440) + Note(t - .28, 554) + Note(t - .43, 660)),
                SoundCue.Ambience => .11 * Tone(42, t) * (.55 + .45 * Tone(.25, t)) +
                    .12 * filteredNoise * Math.Pow(Math.Sin(Math.PI * t / duration), 2),
                _ => 0
            };

            double release = cue == SoundCue.Ambience ? 1 : Math.Min(1, (duration - t) / .035);
            samples[i] = (float)(signal * release);
        }

        return samples;
    }

    static double Tone(double frequency, double t) => Math.Sin(2 * Math.PI * frequency * t);
    static double Glide(double frequency, double change, double t) => Tone(frequency + change * t / 2, t);

    static double Pulse(double t, double attack, double decay)
    {
        if (t < 0) return 0;
        return Math.Min(1, t / attack) * Math.Exp(-t * decay);
    }

    static double Click(double t, double noise, double frequency)
    {
        return (.65 * noise + .35 * Tone(frequency, t)) * Pulse(t, .002, 52);
    }

    static double Note(double t, double frequency)
    {
        return (.8 * Tone(frequency, t) + .2 * Tone(frequency * 2, t)) * Pulse(t, .013, 9);
    }
}

