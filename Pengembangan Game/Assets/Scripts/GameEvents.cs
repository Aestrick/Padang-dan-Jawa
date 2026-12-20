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
    /// Dipicu oleh ObserverAI untuk mengirim tingkat bahaya kedekatan musuh (0 = aman, 1 = sangat dekat).
    /// </summary>
    public static event Action<float> OnObserverProximityChanged;

    public static void RaisePowerRestored()
    {
        OnPowerRestored?.Invoke();
    }

    public static void RaiseBatteryChanged(float normalizedBattery, bool isUVMode)
    {
        OnBatteryChanged?.Invoke(normalizedBattery, isUVMode);
    }

    public static void RaiseObserverProximityChanged(float dangerLevel01)
    {
        OnObserverProximityChanged?.Invoke(dangerLevel01);
    }
}
