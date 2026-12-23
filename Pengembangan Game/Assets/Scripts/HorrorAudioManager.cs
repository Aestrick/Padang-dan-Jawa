using UnityEngine;

/// <summary>
/// Pengelola audio horror prosedural berbasis AudioClip.Create tanpa file audio eksternal.
/// Menghasilkan AmbientDrone, FlashlightClick, PickupFuse, DoorOpen, Heartbeat dinamis, dan JumpscareScreech.
/// </summary>
public class HorrorAudioManager : MonoBehaviour
{
    public static HorrorAudioManager Instance { get; private set; }

    [Header("Pengaturan Volume")]
    [SerializeField] private float masterVolume = 0.85f;
    [SerializeField] private float ambientVolume = 0.35f;

    private const int SampleRate = 44100;

    private AudioSource _ambientSource;
    private AudioSource _sfxSource;
    private AudioSource _heartbeatSource;

    private AudioClip _ambientDroneClip;
    private AudioClip _flashlightClickClip;
    private AudioClip _pickupFuseClip;
    private AudioClip _doorOpenClip;
    private AudioClip _heartbeatClip;
    private AudioClip _jumpscareScreechClip;
    private AudioClip _awakeningAlarmClip;

    private float _heartbeatIntensity;
    private float _heartbeatTimer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _ambientSource = gameObject.AddComponent<AudioSource>();
        _ambientSource.loop = true;
        _ambientSource.playOnAwake = false;
        _ambientSource.spatialBlend = 0f;

        _sfxSource = gameObject.AddComponent<AudioSource>();
        _sfxSource.playOnAwake = false;
        _sfxSource.spatialBlend = 0f;

        _heartbeatSource = gameObject.AddComponent<AudioSource>();
        _heartbeatSource.playOnAwake = false;
        _heartbeatSource.spatialBlend = 0f;

        GenerateAllProceduralClips();
    }

    private void OnEnable()
    {
        GameEvents.OnObserverAwakened += PlayAwakeningAlarm;
    }

    private void OnDisable()
    {
        GameEvents.OnObserverAwakened -= PlayAwakeningAlarm;
    }

    private void Start()
    {
        if (GameDataManager.Instance != null)
        {
            masterVolume = Mathf.Clamp01(GameDataManager.Instance.masterVolume);
        }
        AudioListener.volume = masterVolume;

        if (_ambientSource != null && _ambientDroneClip != null)
        {
            _ambientSource.clip = _ambientDroneClip;
            _ambientSource.volume = ambientVolume * masterVolume;
            _ambientSource.Play();
        }
    }

    public void SetMasterVolume(float volume)
    {
        masterVolume = Mathf.Clamp01(volume);
        AudioListener.volume = masterVolume;
        if (_ambientSource != null)
        {
            _ambientSource.volume = ambientVolume * masterVolume;
        }
    }

    private void Update()
    {
        // Putar detak jantung dengan tempo & volume meningkat saat The Observer makin dekat
        if (_heartbeatIntensity > 0.04f && _heartbeatClip != null && _heartbeatSource != null)
        {
            _heartbeatTimer -= Time.deltaTime;
            if (_heartbeatTimer <= 0f)
            {
                _heartbeatTimer = Mathf.Lerp(1.15f, 0.28f, _heartbeatIntensity);
                _heartbeatSource.pitch = Mathf.Lerp(0.92f, 1.22f, _heartbeatIntensity);
                _heartbeatSource.PlayOneShot(_heartbeatClip, Mathf.Lerp(0.25f, 0.95f, _heartbeatIntensity) * masterVolume);
            }
        }
        else
        {
            _heartbeatTimer = 0f;
        }
    }

    public void SetHeartbeatIntensity(float normalized)
    {
        _heartbeatIntensity = Mathf.Clamp01(normalized);
    }

    public void PlayFlashlightClick()
    {
        if (_sfxSource == null || _flashlightClickClip == null) return;
        _sfxSource.pitch = Random.Range(0.95f, 1.05f);
        _sfxSource.PlayOneShot(_flashlightClickClip, 0.7f * masterVolume);
    }

    public void PlayPickupFuse()
    {
        if (_sfxSource == null || _pickupFuseClip == null) return;
        _sfxSource.pitch = Random.Range(0.96f, 1.06f);
        _sfxSource.PlayOneShot(_pickupFuseClip, 0.8f * masterVolume);
    }

    public void PlayDoorOpen()
    {
        if (_sfxSource == null || _doorOpenClip == null) return;
        _sfxSource.pitch = 1f;
        _sfxSource.PlayOneShot(_doorOpenClip, 0.9f * masterVolume);
    }

    public void PlayJumpscareScreech()
    {
        if (_sfxSource == null || _jumpscareScreechClip == null) return;
        _heartbeatIntensity = 0f;
        _sfxSource.pitch = 1f;
        _sfxSource.PlayOneShot(_jumpscareScreechClip, 1.0f * masterVolume);
    }

    public void PlayAwakeningAlarm()
    {
        if (_sfxSource == null || _awakeningAlarmClip == null) return;
        _sfxSource.pitch = 1f;
        _sfxSource.PlayOneShot(_awakeningAlarmClip, 0.9f * masterVolume);
    }

    private void GenerateAllProceduralClips()
    {
        _ambientDroneClip = CreateAmbientDrone(5.0f);
        _flashlightClickClip = CreateFlashlightClick();
        _pickupFuseClip = CreatePickupFuse();
        _doorOpenClip = CreateDoorOpen(1.8f);
        _heartbeatClip = CreateHeartbeat();
        _jumpscareScreechClip = CreateJumpscareScreech(1.1f);
        _awakeningAlarmClip = CreateAwakeningAlarm(1.5f);
    }

    private static AudioClip CreateAmbientDrone(float duration)
    {
        int samples = Mathf.RoundToInt(duration * SampleRate);
        float[] data = new float[samples];
        System.Random rng = new System.Random(109);
        float lp = 0f;

        float f1 = Mathf.Round(42f * duration) / duration;
        float f2 = Mathf.Round(63f * duration) / duration;
        float lfoF = Mathf.Round(0.5f * duration) / duration;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SampleRate;
            float lfo = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * lfoF * t);
            float hum = Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.38f + Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.20f * lfo;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += 0.015f * (white - lp);
            data[i] = Mathf.Clamp((hum + lp * 1.4f) * 0.6f, -0.95f, 0.95f);
        }

        return BuildClip("AmbientDrone", data);
    }

    private static AudioClip CreateFlashlightClick()
    {
        int samples = (int)(0.065f * SampleRate);
        float[] data = new float[samples];
        System.Random rng = new System.Random(209);

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SampleRate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            float c1 = Mathf.Exp(-t * 260f) * (Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.6f + white * 0.45f);
            float t2 = t - 0.02f;
            float c2 = t2 > 0f ? Mathf.Exp(-t2 * 300f) * (Mathf.Sin(2f * Mathf.PI * 3500f * t2) * 0.65f + white * 0.35f) : 0f;
            data[i] = Mathf.Clamp((c1 + c2) * 0.85f, -0.95f, 0.95f);
        }

        return BuildClip("FlashlightClick", data);
    }

    private static AudioClip CreatePickupFuse()
    {
        int samples = (int)(0.28f * SampleRate);
        float[] data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SampleRate;
            float clunk = Mathf.Sin(2f * Mathf.PI * (150f * Mathf.Exp(-t * 12f)) * t) * Mathf.Exp(-t * 22f) * 0.7f;
            float chime = t > 0.07f ? Mathf.Sin(2f * Mathf.PI * 880f * (t - 0.07f)) * Mathf.Exp(-(t - 0.07f) * 14f) * 0.45f : 0f;
            data[i] = Mathf.Clamp(clunk + chime, -0.95f, 0.95f);
        }

        return BuildClip("PickupFuse", data);
    }

    private static AudioClip CreateDoorOpen(float duration)
    {
        int samples = Mathf.RoundToInt(duration * SampleRate);
        float[] data = new float[samples];
        System.Random rng = new System.Random(309);
        float lp = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / duration;
            float env = Mathf.Clamp01(u * 6f) * Mathf.Clamp01((1f - u) * 5f);
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += 0.08f * (white - lp);
            float grind = Mathf.Sin(2f * Mathf.PI * (76f + 16f * Mathf.Sin(2f * Mathf.PI * 4.5f * t)) * t) * 0.45f;
            data[i] = Mathf.Clamp((lp * 0.75f + grind) * env * 0.88f, -0.95f, 0.95f);
        }

        return BuildClip("DoorOpen", data);
    }

    private static AudioClip CreateHeartbeat()
    {
        int samples = (int)(0.45f * SampleRate);
        float[] data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SampleRate;
            float lub = Mathf.Sin(2f * Mathf.PI * (52f - 16f * t) * t) * Mathf.Exp(-t * 16f) * Mathf.Clamp01(t * 90f);
            float t2 = t - 0.16f;
            float dub = t2 > 0f ? Mathf.Sin(2f * Mathf.PI * (64f - 18f * t2) * t2) * Mathf.Exp(-t2 * 22f) * Mathf.Clamp01(t2 * 100f) * 0.78f : 0f;
            data[i] = Mathf.Clamp((lub + dub) * 0.92f, -0.95f, 0.95f);
        }

        return BuildClip("Heartbeat", data);
    }

    private static AudioClip CreateJumpscareScreech(float duration)
    {
        int samples = Mathf.RoundToInt(duration * SampleRate);
        float[] data = new float[samples];
        System.Random rng = new System.Random(666);

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SampleRate;
            float env = Mathf.Clamp01(t / 0.015f) * Mathf.Exp(-t * 1.8f);
            float slam = Mathf.Sin(2f * Mathf.PI * (88f * Mathf.Exp(-t * 4f) + 32f) * t) * Mathf.Exp(-t * 3.5f) * 0.8f;
            float mod = Mathf.Sin(2f * Mathf.PI * 92f * t) * 260f;
            float s1 = Mathf.Sin(2f * Mathf.PI * (760f + mod) * t);
            float s2 = Mathf.Sin(2f * Mathf.PI * (1180f - mod * 0.7f) * t);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.6f;
            float raw = (slam + (s1 + s2 * 0.85f + noise) * 0.65f) * env;
            data[i] = Mathf.Clamp((float)System.Math.Tanh(raw * 2.6f), -0.98f, 0.98f);
        }

        return BuildClip("JumpscareScreech", data);
    }

    private static AudioClip CreateAwakeningAlarm(float duration)
    {
        int samples = Mathf.RoundToInt(duration * SampleRate);
        float[] data = new float[samples];
        System.Random rng = new System.Random(409);

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / duration;
            float env = Mathf.Clamp01(u * 12f) * Mathf.Clamp01((1f - u) * 3.5f);
            float pulse = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 5.5f * t);
            float buzz = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.45f
                       + Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.25f
                       + Mathf.Sin(2f * Mathf.PI * (440f - 90f * u) * t) * 0.30f * pulse;
            float staticNoise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.18f * pulse;
            data[i] = Mathf.Clamp((buzz + staticNoise) * env * 0.85f, -0.95f, 0.95f);
        }

        return BuildClip("AwakeningAlarm", data);
    }

    private static AudioClip BuildClip(string clipName, float[] data)
    {
        AudioClip clip = AudioClip.Create(clipName, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
