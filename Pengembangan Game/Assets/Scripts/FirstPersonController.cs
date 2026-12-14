using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Kontroler First-Person menggunakan CharacterController serta Keyboard.current & Mouse.current
/// dari Unity New Input System (tanpa membutuhkan InputActionAsset di Inspector).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Referensi Kamera & Senter")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Light flashlight;

    [Header("Pengaturan Gerakan")]
    [SerializeField] private float walkSpeed = 4.5f;
    [SerializeField] private float sprintSpeed = 7.5f;
    [SerializeField] private float gravity = -19.62f;

    [Header("Pengaturan Kamera")]
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float minPitch = -85f;
    [SerializeField] private float maxPitch = 85f;

    private CharacterController _controller;
    private float _pitch;
    private float _verticalVelocity;
    private bool _isLockedForJumpscare;
    private Transform _jumpscareTarget;

    public bool IsFlashlightOn => flashlight != null && flashlight.enabled;
    public Camera PlayerCamera => cameraTransform != null ? cameraTransform.GetComponent<Camera>() : null;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
    }

    private void Start()
    {
        // Kunci kursor di tengah layar saat gameplay FPS dimulai
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (_isLockedForJumpscare)
        {
            UpdateJumpscareLook();
            return;
        }

        HandleMouseLook();
        HandleMovement();
        HandleFlashlightToggle();
    }

    private void HandleMouseLook()
    {
        if (Mouse.current == null || cameraTransform == null) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        float yaw = mouseDelta.x * mouseSensitivity;
        float pitchDelta = mouseDelta.y * mouseSensitivity;

        // Putar badan pemain secara horizontal dan kamera secara vertikal dengan batas -85..85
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
        bool isSprinting = Keyboard.current.leftShiftKey.isPressed;
        float currentSpeed = isSprinting ? sprintSpeed : walkSpeed;

        // Terapkan gravitasi agar pemain tetap menapak lantai
        if (_controller.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f;
        }
        _verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveDir * currentSpeed + Vector3.up * _verticalVelocity;
        _controller.Move(velocity * Time.deltaTime);
    }

    private void HandleFlashlightToggle()
    {
        if (Keyboard.current == null || flashlight == null) return;

        // Tekan tombol F untuk menyalakan / mematikan Spotlight senter + bunyi klik
        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            flashlight.enabled = !flashlight.enabled;
            if (HorrorAudioManager.Instance != null)
            {
                HorrorAudioManager.Instance.PlayFlashlightClick();
            }
        }
    }

    /// <summary>
    /// Mengunci kontrol pemain dan memaksa kamera menoleh ke wajah The Observer saat Jumpscare.
    /// </summary>
    public void LockForJumpscare(Transform target)
    {
        _isLockedForJumpscare = true;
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
