using FMODUnity;
using UnityEngine;

[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    private const string VolumeSettingsVersionKey = "Audio.VolumeSettingsVersion";
    private const int CurrentVolumeSettingsVersion = 1;

    [Header("Master (%)")]
    [SerializeField] private bool m_MuteAll;
    [SerializeField, Range(0f, 100f)] private float m_Master = 100f;

    [Header("Music (%)")]
    [SerializeField, Range(0f, 100f)] private float m_Music = 100f;
    [SerializeField, Range(0f, 100f)] private float m_Intro = 100f;
    [SerializeField, Range(0f, 100f)] private float m_Gameplay = 100f;

    [Header("SFX (%)")]
    [SerializeField, Range(0f, 100f)] private float m_SFX = 100f;

    [Header("Mario (SFX) (%)")]
    [SerializeField, Range(0f, 100f)] private float m_Mario = 100f;
    [SerializeField, Range(0f, 100f)] private float m_Voice = 100f;
    [SerializeField, Range(0f, 100f)] private float m_Footsteps = 100f;

    [Header("World (%)")]
    [SerializeField, Range(0f, 100f)] private float m_Enemies = 100f;
    [SerializeField, Range(0f, 100f)] private float m_Environment = 100f;
    [SerializeField, Range(0f, 100f)] private float m_Interactables = 100f;

    [Header("UI (%)")]
    [SerializeField, Range(0f, 100f)] private float m_UI = 100f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        MigrateLegacyVolumePreferences();
        m_Master = PlayerPrefs.GetFloat("Audio.Master", m_Master);
        m_Music = PlayerPrefs.GetFloat("Audio.Music", m_Music);
        m_SFX = PlayerPrefs.GetFloat("Audio.SFX", m_SFX);
        m_UI = PlayerPrefs.GetFloat("Audio.UI", m_UI);
        m_MuteAll = PlayerPrefs.GetInt("Audio.MuteAll", m_MuteAll ? 1 : 0) != 0;
    }

    private static void MigrateLegacyVolumePreferences()
    {
        int l_Version = PlayerPrefs.GetInt(VolumeSettingsVersionKey, 0);
        if (l_Version >= CurrentVolumeSettingsVersion)
            return;

        MigrateLegacyVolumePreference("Audio.Master");
        MigrateLegacyVolumePreference("Audio.Music");
        MigrateLegacyVolumePreference("Audio.SFX");
        MigrateLegacyVolumePreference("Audio.UI");

        PlayerPrefs.SetInt(VolumeSettingsVersionKey, CurrentVolumeSettingsVersion);
        PlayerPrefs.Save();
    }

    private static void MigrateLegacyVolumePreference(string l_Key)
    {
        if (!PlayerPrefs.HasKey(l_Key))
            return;

        float l_Value = PlayerPrefs.GetFloat(l_Key);
        if (l_Value > 0f && l_Value <= 1f)
            PlayerPrefs.SetFloat(l_Key, l_Value * 100f);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable()
    {
        if (Instance == null) Instance = this;
        if (Instance == this) ApplyMix();
    }

#if UNITY_EDITOR
    private volatile bool m_MixChanged;

    private void OnValidate() => m_MixChanged = true;

    private void Update()
    {
        if (!m_MixChanged || Instance != this) return;
        m_MixChanged = false;
        ApplyMix();
    }
#endif

    public void SetMute(bool muted)
    {
        m_MuteAll = muted;
        PlayerPrefs.SetInt("Audio.MuteAll", muted ? 1 : 0);
        ApplyMix();
    }

    public void SetMasterVolume(float percent)
    {
        m_Master = Mathf.Clamp(percent, 0f, 100f);
        PlayerPrefs.SetFloat("Audio.Master", m_Master);
        ApplyMix();
    }

    public void SetMusicVolume(float percent)
    {
        m_Music = Mathf.Clamp(percent, 0f, 100f);
        PlayerPrefs.SetFloat("Audio.Music", m_Music);
        ApplyMix();
    }

    public void SetSFXVolume(float percent)
    {
        m_SFX = Mathf.Clamp(percent, 0f, 100f);
        PlayerPrefs.SetFloat("Audio.SFX", m_SFX);
        ApplyMix();
    }

    public void SetUIVolume(float percent)
    {
        m_UI = Mathf.Clamp(percent, 0f, 100f);
        PlayerPrefs.SetFloat("Audio.UI", m_UI);
        ApplyMix();
    }

    public void StopMusic()
    {
        StudioEventEmitter l_MusicEmitter = GetComponent<StudioEventEmitter>();
        if (l_MusicEmitter == null)
        {
            Debug.LogWarning("SoundManager has no FMOD music emitter to stop.", this);
            return;
        }

        l_MusicEmitter.Stop();
    }

    private void ApplyMix()
    {
        if (!RuntimeManager.HaveAllBanksLoaded)
        {
            if (!IsInvoking(nameof(ApplyMix))) Invoke(nameof(ApplyMix), 0.1f);
            return;
        }

        SetBus("bus:/", m_Master, m_MuteAll);
        SetBus("bus:/Music", m_Music);
        SetBus("bus:/Music/Intro", m_Intro);
        SetBus("bus:/Music/Gameplay", m_Gameplay);
        SetBus("bus:/SFX", m_SFX);
        SetBus("bus:/SFX/Mario", m_Mario);
        SetBus("bus:/SFX/Mario/Voice", m_Voice);
        SetBus("bus:/SFX/Mario/Footsteps", m_Footsteps);
        SetBus("bus:/SFX/Enemies", m_Enemies);
        SetBus("bus:/SFX/Environment", m_Environment);
        SetBus("bus:/SFX/Interactables", m_Interactables);
        SetBus("bus:/UI", m_UI);
    }

    private void OnDisable() => CancelInvoke();

    private static void SetBus(string path, float percent, bool? mute = null)
    {
        var result = RuntimeManager.StudioSystem.getBus(path, out var bus);
        if (result == FMOD.RESULT.OK)
            result = bus.setVolume(Mathf.Clamp01(percent / 100f));
        if (result == FMOD.RESULT.OK && mute.HasValue)
            result = bus.setMute(mute.Value);
        if (result != FMOD.RESULT.OK)
            Debug.LogWarning($"FMOD mixer {path}: {result}");
    }
}
