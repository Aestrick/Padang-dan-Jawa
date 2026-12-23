using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Kontroler First-Person menggunakan CharacterController + Keyboard.current & Mouse.current
/// dari Unity New Input System (tanpa InputActionAsset agar tidak rentan NullReference).
/// Mendukung senter Dual-Mode (F = Normal, Q = UV) dengan sistem baterai 0..100 & recharge otomatis.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    public enum FlashlightMode
    {
        Off,
        Normal,
        UV
    }

    [Header("Referensi Kamera & Senter")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Light flashlight;

    [Header("Pengaturan Gerakan & Stamina")]
    [SerializeField] private float walkSpeed = 4.5f;
    [SerializeField] private float sprintSpeed = 7.5f;
    [SerializeField] private float gravity = -19.62f;
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaDrainPerSecond = 26f;
    [SerializeField] private float staminaRegenPerSecond = 18f;
    [SerializeField] private float staminaRecoveryThreshold = 15f;

    [Header("Pengaturan Kamera")]
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float minPitch = -85f;
    [SerializeField] private float maxPitch = 85f;

    [Header("Senter Dual-Mode & Baterai")]
    [SerializeField] private Color normalLightColor = new Color(1f, 0.95f, 0.85f);
    [SerializeField] private float normalRange = 20f;
    [SerializeField] private float normalIntensity = 8f;
    [SerializeField] private float normalSpotAngle = 55f;
    [SerializeField] private Color uvLightColor = new Color(0.58f, 0.16f, 1.0f);
    [SerializeField] private float uvRange = 18f;
    [SerializeField] private float uvIntensity = 10f;
    [SerializeField] private float uvSpotAngle = 55f;
    [SerializeField] private float maxBattery = 100f;
    [SerializeField] private float normalDrainPerSecond = 4.5f;
    [SerializeField] private float uvDrainMultiplier = 2.5f;
    [SerializeField] private float rechargePerSecond = 12.0f;

    private CharacterController _controller;
    private float _pitch;
    private float _verticalVelocity;
    private float _battery;
    private float _stamina;
    private bool _isStaminaExhausted;
    private FlashlightMode _flashlightMode = FlashlightMode.Normal;

    private bool _isInputLocked;
    private bool _isLockedForJumpscare;
    private Transform _jumpscareTarget;

    // Properti publik untuk dibaca oleh ObserverAI, UVClueText, PauseMenuUI, dan HUD
    public bool IsFlashlightOn => _flashlightMode == FlashlightMode.Normal && flashlight != null && flashlight.enabled;
    public bool IsUVMode => _flashlightMode == FlashlightMode.UV && flashlight != null && flashlight.enabled;
    public bool IsAnyFlashlightOn => _flashlightMode != FlashlightMode.Off && flashlight != null && flashlight.enabled;
    public bool IsInputLocked => _isInputLocked || _isLockedForJumpscare;
    public bool IsLockedForJumpscare => _isLockedForJumpscare;
    public FlashlightMode CurrentFlashlightMode => _flashlightMode;
    public float BatteryNormalized => maxBattery > 0f ? _battery / maxBattery : 0f;
    public float StaminaNormalized => maxStamina > 0f ? _stamina / maxStamina : 0f;
    public bool IsStaminaExhausted => _isStaminaExhausted;
    public float MouseSensitivity => mouseSensitivity;
    public Camera PlayerCamera => cameraTransform != null ? cameraTransform.GetComponent<Camera>() : null;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _battery = maxBattery;
        _stamina = maxStamina;
        _isStaminaExhausted = false;
    }

    private void OnEnable()
    {
        GameEvents.OnSettingsChanged += HandleSettingsChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnSettingsChanged -= HandleSettingsChanged;
    }

    private void Start()
    {
        // Kunci kursor di tengah layar saat gameplay FPS dimulai
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        GameDataManager data = GameDataManager.EnsureInstance();
        if (data != null)
        {
            mouseSensitivity = Mathf.Clamp(data.mouseSensitivity, 0.02f, 1.0f);
        }

        ApplyFlashlightModeVisuals();
        GameEvents.RaiseBatteryChanged(BatteryNormalized, IsUVMode);
        GameEvents.RaiseStaminaChanged(StaminaNormalized, _isStaminaExhausted);
    }

    private void HandleSettingsChanged(float newSensitivity, float newVolume)
    {
        mouseSensitivity = Mathf.Clamp(newSensitivity, 0.02f, 1.0f);
    }

    public void SetMouseSensitivity(float value)
    {
        mouseSensitivity = Mathf.Clamp(value, 0.02f, 1.0f);
    }

    /// <summary>
    /// Menambah daya baterai senter (misalnya dari BatteryPickup +45%).
    /// </summary>
    public void AddBattery(float amount)
    {
        if (amount <= 0f) return;
        _battery = Mathf.Min(maxBattery, _battery + amount);
        GameEvents.RaiseBatteryChanged(BatteryNormalized, IsUVMode);
    }

    private void Update()
    {
        if (_isLockedForJumpscare)
        {
            UpdateJumpscareLook();
            return;
        }

        // Baterai tetap diperbarui agar tidak berhenti saat membuka Note/Keypad
        UpdateFlashlightBattery();

        if (_isInputLocked)
        {
            ApplyGravityOnly();
            return;
        }

        HandleMouseLook();
        HandleMovement();
        HandleFlashlightInput();
    }

    /// <summary>
    /// Dipanggil oleh KeypadUI atau NoteReaderUI untuk mengunci gerak & mouse look sementara
    /// saat pemain sedang mengetik kode atau membaca catatan cerita.
    /// </summary>
    public void SetInputLocked(bool locked)
    {
        _isInputLocked = locked;
    }

    private void HandleMouseLook()
    {
        if (Mouse.current == null || cameraTransform == null) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        float yaw = mouseDelta.x * mouseSensitivity;
        float pitchDelta = mouseDelta.y * mouseSensitivity;

        transform.Rotate(Vector3.up * yaw);
        _pitch = Mathf.Clamp(_pitch - pitchDelta, minPitch, maxPitch);
        cameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
    }

    private void HandleMovement()
    {
        if (Keyboard.current == null) return;

        float moveX = 0f;
        float moveZ = 0f;

        if (Keyboard.current.aKey.isPressed) moveX -= 1f;
        if (Keyboard.current.dKey.isPressed) moveX += 1f;
        if (Keyboard.current.sKey.isPressed) moveZ -= 1f;
        if (Keyboard.current.wKey.isPressed) moveZ += 1f;

        Vector3 moveDir = (transform.right * moveX + transform.forward * moveZ).normalized;
        bool isMoving = moveDir.sqrMagnitude > 0.01f;
        bool wantsSprint = Keyboard.current.leftShiftKey.isPressed && isMoving;
        bool canSprint = wantsSprint && !_isStaminaExhausted && _stamina > 0.01f;

        UpdateStamina(canSprint);

        float currentSpeed = canSprint ? sprintSpeed : walkSpeed;

        if (_controller.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f;
        }
        _verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveDir * currentSpeed + Vector3.up * _verticalVelocity;
        _controller.Move(velocity * Time.deltaTime);
    }

    private void UpdateStamina(bool isSprinting)
    {
        float prevStamina = _stamina;
        bool prevExhausted = _isStaminaExhausted;

        if (isSprinting)
        {
            _stamina = Mathf.Max(0f, _stamina - staminaDrainPerSecond * Time.deltaTime);
            if (_stamina <= 0.01f)
            {
                _stamina = 0f;
                _isStaminaExhausted = true;
            }
        }
        else if (_stamina < maxStamina)
        {
            _stamina = Mathf.Min(maxStamina, _stamina + staminaRegenPerSecond * Time.deltaTime);
            if (_isStaminaExhausted && _stamina >= staminaRecoveryThreshold)
            {
                _isStaminaExhausted = false;
            }
        }

        if (!Mathf.Approximately(prevStamina, _stamina) || prevExhausted != _isStaminaExhausted)
        {
            GameEvents.RaiseStaminaChanged(StaminaNormalized, _isStaminaExhausted);
        }
    }

    private void ApplyGravityOnly()
    {
        if (_controller.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f;
        }
        _verticalVelocity += gravity * Time.deltaTime;
        _controller.Move(Vector3.up * (_verticalVelocity * Time.deltaTime));
    }

    private void HandleFlashlightInput()
    {
        if (Keyboard.current == null || flashlight == null) return;

        // Tombol F: Toggle Senter Normal (putih-hangat, range 25, drain 1x)
        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            ToggleFlashlightMode(FlashlightMode.Normal);
        }
        // Tombol Q: Toggle Senter UV (ungu terang, range 18, drain 2.5x)
        else if (Keyboard.current.qKey.wasPressedThisFrame)
        {
            ToggleFlashlightMode(FlashlightMode.UV);
        }
    }

    private void ToggleFlashlightMode(FlashlightMode targetMode)
    {
        if (_flashlightMode == targetMode)
        {
            _flashlightMode = FlashlightMode.Off;
        }
        else if (_battery > 1f)
        {
            _flashlightMode = targetMode;
        }
        else
        {
            _flashlightMode = FlashlightMode.Off;
        }

        ApplyFlashlightModeVisuals();
        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.PlayFlashlightClick();
        }
        GameEvents.RaiseBatteryChanged(BatteryNormalized, IsUVMode);
    }

    private void UpdateFlashlightBattery()
    {
        if (_flashlightMode == FlashlightMode.Off)
        {
            // Recharge perlahan saat semua senter mati agar pemain tidak pernah soft-lock
            if (_battery < maxBattery)
            {
                _battery = Mathf.Min(maxBattery, _battery + rechargePerSecond * Time.deltaTime);
                GameEvents.RaiseBatteryChanged(BatteryNormalized, false);
            }
            return;
        }

        float drainRate = _flashlightMode == FlashlightMode.UV
            ? normalDrainPerSecond * uvDrainMultiplier
            : normalDrainPerSecond;

        _battery = Mathf.Max(0f, _battery - drainRate * Time.deltaTime);

        if (_battery <= 0.01f)
        {
            _flashlightMode = FlashlightMode.Off;
            ApplyFlashlightModeVisuals();
            if (HorrorAudioManager.Instance != null)
            {
                HorrorAudioManager.Instance.PlayFlashlightClick();
            }
        }

        GameEvents.RaiseBatteryChanged(BatteryNormalized, IsUVMode);
    }

    private void ApplyFlashlightModeVisuals()
    {
        if (flashlight == null) return;

        switch (_flashlightMode)
        {
            case FlashlightMode.Off:
                flashlight.enabled = false;
                break;

            case FlashlightMode.Normal:
                flashlight.enabled = true;
                flashlight.color = normalLightColor;
                flashlight.range = normalRange;
                flashlight.intensity = normalIntensity;
                flashlight.spotAngle = normalSpotAngle;
                break;

            case FlashlightMode.UV:
                flashlight.enabled = true;
                flashlight.color = uvLightColor;
                flashlight.range = uvRange;
                flashlight.intensity = uvIntensity;
                flashlight.spotAngle = uvSpotAngle;
                break;
        }
    }

    /// <summary>
    /// Mengunci kontrol pemain dan memaksa kamera menoleh ke wajah The Observer saat Jumpscare.
    /// </summary>
    public void LockForJumpscare(Transform target)
    {
        _isLockedForJumpscare = true;
        _isInputLocked = true;
        _jumpscareTarget = target;
    }

    private void UpdateJumpscareLook()
    {
        if (cameraTransform == null || _jumpscareTarget == null) return;

        Vector3 dir = (_jumpscareTarget.position - cameraTransform.position).normalized;
        Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
        cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, targetRot, Time.deltaTime * 22f);
    }
}
