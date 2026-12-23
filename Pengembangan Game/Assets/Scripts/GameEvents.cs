using System;

/// <summary>
/// Event Bus statis berbasis C# Action untuk menerapkan Event-Driven Architecture.
/// Alasan: Memisahkan (decoupling) antar sistem seperti FuseBox, KeypadDoor, FirstPersonController,
/// ObserverAI, HUD, dan Post-Processing agar tidak saling memegang referensi langsung yang rumit.
/// PENTING: Setiap listener WAJIB subscribe di OnEnable() dan unsubscribe di OnDisable()
/// agar tidak terjadi MissingReferenceException atau pemanggilan event ganda saat reload scene.
/// </summary>
public static class GameEvents
{
    /// <summary>
    /// Dipicu oleh FuseBox saat seluruh 3 sekring selesai dipasang.
    /// </summary>
    public static event Action OnPowerRestored;

    /// <summary>
    /// Dipicu oleh FirstPersonController saat persentase baterai (0..1) atau mode UV berubah.
    /// </summary>
    public static event Action<float, bool> OnBatteryChanged;

    /// <summary>
    /// Dipicu oleh FirstPersonController saat stamina (0..1) atau status kelelahan berubah.
    /// </summary>
    public static event Action<float, bool> OnStaminaChanged;

    /// <summary>
    /// Dipicu oleh ObserverAI untuk mengirim tingkat bahaya kedekatan musuh (0 = aman, 1 = sangat dekat).
    /// </summary>
    public static event Action<float> OnObserverProximityChanged;

    /// <summary>
    /// Dipicu saat pemain mengambil sekring pertama untuk membangunkan The Observer dari state Dormant.
    /// </summary>
    public static event Action OnObserverAwakened;

    /// <summary>
    /// Dipicu saat pemain mengambil sekring baru (mengirim total sekring yang sudah diambil di sesi ini).
    /// </summary>
    public static event Action<int> OnFuseCollected;

    /// <summary>
    /// Dipicu oleh FuseBox setiap kali sekring dipasang (installedCount, requiredCount).
    /// </summary>
    public static event Action<int, int> OnFuseInstalled;

    /// <summary>
    /// Dipicu saat pemain mengambil ID Card Teknisi.
    /// </summary>
    public static event Action OnKeycardCollected;

    /// <summary>
    /// Dipicu saat pemain pertama kali menyorot salah satu potongan kode UV (partIndex: 1 atau 2).
    /// </summary>
    public static event Action<int> OnUVClueScanned;

    /// <summary>
    /// Dipicu saat KeypadDoor berhasil dibuka dengan kode 4 digit yang benar.
    /// </summary>
    public static event Action OnExitDoorUnlocked;

    /// <summary>
    /// Dipicu saat pengaturan sensitivity atau master volume diubah (PauseMenuUI).
    /// </summary>
    public static event Action<float, float> OnSettingsChanged;

    public static void RaisePowerRestored()
    {
        OnPowerRestored?.Invoke();
    }

    public static void RaiseBatteryChanged(float normalizedBattery, bool isUVMode)
    {
        OnBatteryChanged?.Invoke(normalizedBattery, isUVMode);
    }

    public static void RaiseStaminaChanged(float normalizedStamina, bool isExhausted)
    {
        OnStaminaChanged?.Invoke(normalizedStamina, isExhausted);
    }

    public static void RaiseObserverProximityChanged(float dangerLevel01)
    {
        OnObserverProximityChanged?.Invoke(dangerLevel01);
    }

    public static void RaiseObserverAwakened()
    {
        OnObserverAwakened?.Invoke();
    }

    public static void RaiseFuseCollected(int totalCollected)
    {
        OnFuseCollected?.Invoke(totalCollected);
    }

    public static void RaiseFuseInstalled(int installedCount, int requiredCount)
    {
        OnFuseInstalled?.Invoke(installedCount, requiredCount);
    }

    public static void RaiseKeycardCollected()
    {
        OnKeycardCollected?.Invoke();
    }

    public static void RaiseUVClueScanned(int partIndex)
    {
        OnUVClueScanned?.Invoke(partIndex);
    }

    public static void RaiseExitDoorUnlocked()
    {
        OnExitDoorUnlocked?.Invoke();
    }

    public static void RaiseSettingsChanged(float mouseSensitivity, float masterVolume)
    {
        OnSettingsChanged?.Invoke(mouseSensitivity, masterVolume);
    }
}
