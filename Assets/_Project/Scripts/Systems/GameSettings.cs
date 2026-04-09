using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Persisted player preferences (master volume). Applied on load and when the main-menu slider changes.
/// </summary>
public static class GameSettings
{
    private const string PrefMasterVolume = "GameSettings.MasterVolume";
    private const string PrefMusicVolume = "GameSettings.MusicVolume";
    private const string PrefSfxVolume = "GameSettings.SfxVolume";
    private const string PrefDifficulty = "GameSettings.Difficulty";

    // AudioMixer (Option B)
    // Create an AudioMixer asset named "MainMixer" under a Resources folder:
    // `Assets/Resources/MainMixer.mixer`
    private const string MixerResourcePath = "MainMixer";
    private const string MixerParamMasterDb = "MasterVolDb";
    private const string MixerParamMusicDb = "MusicVolDb";
    private const string MixerParamSfxDb = "SfxVolDb";

    private static AudioMixer _mixer;

    public enum Difficulty
    {
        Easy = 0,
        Medium = 1,
        Hard = 2,
        Asian = 3,
    }

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(PrefMasterVolume, 1f);
        set
        {
            PlayerPrefs.SetFloat(PrefMasterVolume, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            ApplyMasterVolume();
        }
    }

    public static void ApplyMasterVolume()
    {
        AudioListener.volume = MasterVolume;
        ApplyAudioMix();
    }

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(PrefMusicVolume, 1f);
        set
        {
            PlayerPrefs.SetFloat(PrefMusicVolume, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            ApplyAudioMix();
        }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(PrefSfxVolume, 1f);
        set
        {
            PlayerPrefs.SetFloat(PrefSfxVolume, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            ApplyAudioMix();
        }
    }

    /// <summary>
    /// Best-effort audio routing without an AudioMixer:
    /// - Looping sources (or sources with "music" in name/clip) are treated as music.
    /// - Everything else is treated as SFX.
    /// </summary>
    public static void ApplyAudioMix()
    {
        // Preferred: AudioMixer
        if (TryGetMixer(out AudioMixer mixer))
        {
            bool okMaster = TrySetMixerFloat(mixer, MixerParamMasterDb, Linear01ToDb(MasterVolume));
            bool okMusic = TrySetMixerFloat(mixer, MixerParamMusicDb, Linear01ToDb(MusicVolume));
            bool okSfx = TrySetMixerFloat(mixer, MixerParamSfxDb, Linear01ToDb(SfxVolume));

            if (!okMaster || !okMusic || !okSfx)
                WarnMixerParamNamesOnce();
            return;
        }

        AudioSource[] sources = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource a = sources[i];
            if (a == null) continue;

            bool isMusic = a.loop;
            if (!isMusic && a.clip != null)
                isMusic = a.clip.name.IndexOf("music", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (!isMusic)
                isMusic = a.gameObject.name.IndexOf("music", System.StringComparison.OrdinalIgnoreCase) >= 0;

            a.volume = isMusic ? MusicVolume : SfxVolume;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ApplyMixAfterSceneLoad()
    {
        // Ensure volumes apply to AudioSources created during scene load.
        ApplyAudioMix();
    }

    private static bool TryGetMixer(out AudioMixer mixer)
    {
        if (_mixer == null)
            _mixer = Resources.Load<AudioMixer>(MixerResourcePath);
        mixer = _mixer;
        return mixer != null;
    }

    private static float Linear01ToDb(float v01)
    {
        // 0..1 -> -80..0 dB (log curve). Unity mixers treat ~-80dB as silence.
        v01 = Mathf.Clamp01(v01);
        if (v01 <= 0.0001f)
            return -80f;
        return Mathf.Clamp(20f * Mathf.Log10(v01), -80f, 0f);
    }

    private static bool _warnedMixerParams;

    private static bool TrySetMixerFloat(AudioMixer mixer, string paramName, float value)
    {
        if (mixer == null || string.IsNullOrEmpty(paramName))
            return false;

        try
        {
            return mixer.SetFloat(paramName, value);
        }
        catch (System.Exception)
        {
            // Unity throws if the exposed parameter name doesn't exist.
            return false;
        }
    }

    private static void WarnMixerParamNamesOnce()
    {
        if (_warnedMixerParams)
            return;
        _warnedMixerParams = true;

        Debug.LogWarning(
            "AudioMixer exposed parameter name mismatch.\n" +
            $"Expected exposed params: {MixerParamMasterDb}, {MixerParamMusicDb}, {MixerParamSfxDb}\n" +
            "Open MainMixer → Exposed Parameters and rename them to match exactly (case-sensitive).");
    }

    public static Difficulty CurrentDifficulty
    {
        get => (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(PrefDifficulty, (int)Difficulty.Easy), 0, 3);
        set
        {
            PlayerPrefs.SetInt(PrefDifficulty, Mathf.Clamp((int)value, 0, 3));
            PlayerPrefs.Save();
        }
    }

    /// <summary>Chance that a scheduled/random collectible becomes a powerup instead of a coin.</summary>
    public static float PowerupChance01
    {
        get
        {
            switch (CurrentDifficulty)
            {
                case Difficulty.Easy: return 0.75f;
                case Difficulty.Medium: return 0.50f;
                case Difficulty.Hard: return 0.25f;
                case Difficulty.Asian: return 0.00f;
                default: return 0.50f;
            }
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void BootstrapVolume()
    {
        ApplyMasterVolume();
    }
}
