using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerAircraftController : MonoBehaviour
{
    [Header("Speed (m/s)")]
    [SerializeField, Min(0f)] private float cruiseSpeed = 55f;
    [SerializeField, Min(0f)] private float minimumSpeed = 20f;
    [SerializeField, Min(0f)] private float boostSpeed = 90f;
    [SerializeField, Min(0f)] private float accelerationRate = 18f;
    [SerializeField, Min(0f)] private float decelerationRate = 28f;

    [Header("Flight Controls")]
    [SerializeField, Min(0f)] private float pitchRate = 65f;
    [SerializeField, Min(0f)] private float rollRate = 100f;
    [SerializeField, Min(0f)] private float lateralSpeed = 18f;
    [SerializeField, Min(0f)] private float lateralAcceleration = 35f;

    [Header("Camera Follow")]
    [SerializeField] private bool followMainCamera = true;
    [SerializeField] private Vector3 cameraOffset = new(0f, 3f, -12f);
    [SerializeField, Min(0f)] private float cameraSmoothTime = 0.18f;
    [SerializeField, Min(0f)] private float cameraRotationSpeed = 6f;

    private Rigidbody _body;
    private Camera _mainCamera;
    private Vector3 _cameraVelocity;

    public float CurrentSpeed => _body != null ? _body.linearVelocity.magnitude : 0f;
    public float CurrentAltitude => transform.position.y;

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        if (_body == null)
        {
            _body = gameObject.AddComponent<Rigidbody>();
        }

        _body.useGravity = false;
        _body.isKinematic = false;
        _body.interpolation = RigidbodyInterpolation.Interpolate;
        _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        if (_body.linearVelocity.sqrMagnitude < 0.01f)
        {
            _body.linearVelocity = transform.forward * cruiseSpeed;
        }

        _mainCamera = Camera.main;
    }

    private void FixedUpdate()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        float pitchInput = ReadAxis(keyboard.wKey.isPressed, keyboard.sKey.isPressed);
        float rollInput = ReadAxis(keyboard.aKey.isPressed, keyboard.dKey.isPressed);
        float strafeInput = ReadAxis(keyboard.eKey.isPressed, keyboard.qKey.isPressed);

        ApplyFlightRotation(pitchInput, rollInput);
        ApplySpeedControl(keyboard);
        ApplyLateralMovement(strafeInput);
    }

    private void ApplyFlightRotation(float pitchInput, float rollInput)
    {
        // Unity's positive local X rotation pitches the nose down; positive local Z rolls left.
        Vector3 rotation = new(
            pitchInput * pitchRate * Time.fixedDeltaTime,
            0f,
            rollInput * rollRate * Time.fixedDeltaTime
        );

        _body.MoveRotation(_body.rotation * Quaternion.Euler(rotation));
    }

    private void ApplySpeedControl(Keyboard keyboard)
    {
        bool accelerating = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        bool decelerating = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;

        float targetSpeed = accelerating
            ? Mathf.Max(cruiseSpeed, boostSpeed)
            : decelerating
                ? Mathf.Min(cruiseSpeed, minimumSpeed)
                : cruiseSpeed;

        float speedRate = targetSpeed >= Vector3.Dot(_body.linearVelocity, transform.forward)
            ? accelerationRate
            : decelerationRate;

        Vector3 forward = transform.forward;
        float currentForwardSpeed = Vector3.Dot(_body.linearVelocity, forward);
        float nextForwardSpeed = Mathf.MoveTowards(
            currentForwardSpeed,
            targetSpeed,
            speedRate * Time.fixedDeltaTime
        );

        _body.linearVelocity += forward * (nextForwardSpeed - currentForwardSpeed);
    }

    private void ApplyLateralMovement(float strafeInput)
    {
        Vector3 right = transform.right;
        float currentLateralSpeed = Vector3.Dot(_body.linearVelocity, right);
        float targetLateralSpeed = strafeInput * lateralSpeed;
        float nextLateralSpeed = Mathf.MoveTowards(
            currentLateralSpeed,
            targetLateralSpeed,
            lateralAcceleration * Time.fixedDeltaTime
        );

        _body.linearVelocity += right * (nextLateralSpeed - currentLateralSpeed);
    }

    private void LateUpdate()
    {
        if (!followMainCamera)
            return;

        if (_mainCamera == null)
            _mainCamera = Camera.main;
        if (_mainCamera == null)
            return;

        Transform cameraTransform = _mainCamera.transform;
        Vector3 desiredPosition = transform.TransformPoint(cameraOffset);
        cameraTransform.position = Vector3.SmoothDamp(
            cameraTransform.position,
            desiredPosition,
            ref _cameraVelocity,
            cameraSmoothTime
        );

        Vector3 lookTarget = transform.position + transform.forward * 15f;
        Vector3 lookDirection = lookTarget - cameraTransform.position;
        if (lookDirection.sqrMagnitude > 0.001f)
        {
            Quaternion desiredRotation = Quaternion.LookRotation(lookDirection, transform.up);
            cameraTransform.rotation = Quaternion.Slerp(
                cameraTransform.rotation,
                desiredRotation,
                cameraRotationSpeed * Time.deltaTime
            );
        }
    }

    private static float ReadAxis(bool positive, bool negative)
    {
        return (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }
}
