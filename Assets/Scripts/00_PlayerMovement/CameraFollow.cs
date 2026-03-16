using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Auto Target")]
    public bool autoFindTarget = true;
    public string playerTag = "Player";
    public float refindInterval = 0.15f;

    [Tooltip("If true, also searches all loaded scenes more aggressively when normal tag find misses.")]
    public bool aggressiveFindPlayer = true;

    [Tooltip("How often the watchdog checks if camera lost the player.")]
    public float watchdogInterval = 0.20f;

    [Tooltip("If camera is this far from desired position for too long, force recovery.")]
    public float lostFollowDistance = 4.5f;

    [Tooltip("If true, a large mismatch between desired and actual position triggers recovery.")]
    public bool watchdogRecoverLostCamera = true;

    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Centering / Focus Point")]
    public Vector3 focusOffset = new Vector3(0f, 1.0f, 0f);

    [Header("Offset")]
    public Vector3 offset;
    public bool autoComputeOffsetIfZero = true;

    [Header("Isometric Helper (optional)")]
    public bool useDefaultIsometricOffsetIfOffsetZero = false;
    public Vector3 defaultIsometricOffset = new Vector3(-8f, 10f, -8f);

    [Header("Follow Smoothing")]
    public bool smoothFollow = true;
    public float smoothTime = 6f;

    [Header("Vertical Damp")]
    public bool dampVertical = true;
    public float verticalDampTime = 4f;

    [Header("Snap Settings")]
    public float snapDistance = 3f;

    [Header("Spawn / Scene Load Stabilizer")]
    public bool snapAfterSettle = true;
    public int settleFixedFrames = 3;

    [Header("Anti-Clipping / Collision Avoidance")]
    public bool avoidClipping = true;
    public LayerMask clipMask = ~0;
    public float clipSphereRadius = 0.35f;
    public float clipPadding = 0.10f;
    public float minDistanceFromTarget = 1.0f;

    [Header("Camera Settings Lock")]
    public bool enforceSceneCameraSettings = true;
    public bool enforceRotation = true;
    public bool enforceProjection = true;
    public int enforceFramesAfterEnable = 2;

    [Header("Jitter Fix: Smooth Focus Point")]
    public bool smoothFocusPoint = true;
    public float focusSmoothTimeXZ = 0.10f;
    public float focusSmoothTimeY = 0.14f;
    public float maxFocusSpeed = 0f;

    [Header("Jitter Fix: Camera Position Integrator")]
    public bool useSmoothDampForCamera = true;
    public bool useUnscaledDeltaTimeForCamera = true;
    public float maxCameraSpeed = 0f;

    [Header("Spawn Window (No snap while things still load)")]
    public float initialNoSnapSeconds = 0.60f;
    public float initialSnapDistanceMultiplier = 6.0f;
    public bool convertSpawnSnapsToSoftSnap = true;
    public float softSnapDuration = 0.25f;

    [Header("Load / Save Stabilization")]
    public bool stabilizeOnTeleportJump = true;
    public float teleportJumpDistance = 2.5f;
    public int postTeleportIgnoreFrames = 2;
    public int stableFramesRequired = 4;
    public float stableDeltaThreshold = 0.02f;
    public float stabilizeTimeoutSeconds = 1.0f;
    public bool keepCameraStillWhileStabilizing = true;

    [Header("Recovery / Interrupted Script Protection")]
    [Tooltip("If another script moves the player after camera already acquired, force reacquire and snap.")]
    public bool recoverWhenTargetJumpsFar = true;

    [Tooltip("If target focus jumps farther than this, assume teleport / reposition.")]
    public float hardRecoverJumpDistance = 6f;

    [Tooltip("If target becomes invalid, keep trying every frame until recovered.")]
    public bool instantRetryWhenTargetMissing = true;

    [Tooltip("If camera is far from desired after reacquire, force hard snap instead of waiting.")]
    public bool hardSnapOnRecovery = true;

    [Tooltip("Seconds after scene load where camera will repeatedly reacquire player.")]
    public float repeatedRecoveryWindowAfterSceneLoad = 1.5f;

    private Camera _cam;

    private Quaternion _sceneRotation;
    private bool _sceneIsOrtho;
    private float _sceneOrthoSize;
    private float _sceneFov;

    private Vector3 _sceneStartCamPos;
    private bool _didComputeOffsetOnce = false;
    private bool _offsetWasAutoComputed = false;
    private int _lastSceneHandle = -1;

    private float _nextRefindTimeUnscaled = 0f;
    private float _nextWatchdogTimeUnscaled = 0f;
    private float _spawnPhaseEndUnscaled = 0f;
    private float _recoveryWindowEndUnscaled = 0f;

    private bool _forceSnapThisFrame = false;

    private Vector3 _camSmoothVel;
    private Vector3 _focusVel;
    private Vector3 _smoothedFocus;
    private bool _hasFocusInit = false;

    private bool _softSnapping = false;
    private float _softSnapT0 = 0f;
    private float _softSnapT1 = 0f;
    private Vector3 _softFrom;
    private Vector3 _softTo;

    private bool _stabilizing = false;
    private int _stabilizeIgnoreLeft = 0;
    private int _stableFrameCount = 0;
    private float _stabilizeTimeoutAtUnscaled = -1f;

    private Vector3 _lastRawFocusForTeleport = Vector3.zero;
    private Vector3 _prevRawFocusForStability = Vector3.zero;
    private bool _hasLastRawFocusForTeleport = false;
    private bool _hasPrevRawFocusForStability = false;

    private Coroutine _settleRoutine;
    private Coroutine _delayedAcquireRoutine;
    private Coroutine _enforceRoutine;

    private void Awake()
    {
        _cam = GetComponent<Camera>();
        CaptureSceneDefaultsForThisScene(true);
    }

    private void OnEnable()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        SceneManager.activeSceneChanged += OnActiveSceneChanged;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        _forceSnapThisFrame = true;
        _spawnPhaseEndUnscaled = Time.unscaledTime + Mathf.Max(0f, initialNoSnapSeconds);
        _recoveryWindowEndUnscaled = Time.unscaledTime + Mathf.Max(0f, repeatedRecoveryWindowAfterSceneLoad);

        BeginStabilizeWindow();

        if (enforceSceneCameraSettings)
            StartEnforceRoutine();

        if (_delayedAcquireRoutine != null) StopCoroutine(_delayedAcquireRoutine);
        _delayedAcquireRoutine = StartCoroutine(DelayedAcquire());
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        if (enforceSceneCameraSettings)
            StartEnforceRoutine();

        ForceAcquirePlayerAndSnap(true);

        if (_delayedAcquireRoutine != null) StopCoroutine(_delayedAcquireRoutine);
        _delayedAcquireRoutine = StartCoroutine(DelayedAcquire());

        if (target != null)
            EnsureOffsetInitialized();

        if (target != null)
            ResetSmoothedFocusToRaw();

        _camSmoothVel = Vector3.zero;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CaptureSceneDefaultsForThisScene(true);

        _spawnPhaseEndUnscaled = Time.unscaledTime + Mathf.Max(0f, initialNoSnapSeconds);
        _recoveryWindowEndUnscaled = Time.unscaledTime + Mathf.Max(0f, repeatedRecoveryWindowAfterSceneLoad);

        BeginStabilizeWindow();
        ForceAcquirePlayerAndSnap(true);
        StartSettleSnapRoutine();
    }

    private void OnActiveSceneChanged(Scene oldScene, Scene newScene)
    {
        CaptureSceneDefaultsForThisScene(true);

        _spawnPhaseEndUnscaled = Time.unscaledTime + Mathf.Max(0f, initialNoSnapSeconds);
        _recoveryWindowEndUnscaled = Time.unscaledTime + Mathf.Max(0f, repeatedRecoveryWindowAfterSceneLoad);

        BeginStabilizeWindow();
        ForceAcquirePlayerAndSnap(true);
        StartSettleSnapRoutine();
    }

    private void CaptureSceneDefaultsForThisScene(bool forceResetAutoOffset)
    {
        Scene s = SceneManager.GetActiveScene();
        _lastSceneHandle = s.handle;

        if (_cam == null) _cam = GetComponent<Camera>();

        _sceneRotation = transform.rotation;

        if (_cam != null)
        {
            _sceneIsOrtho = _cam.orthographic;
            _sceneOrthoSize = _cam.orthographicSize;
            _sceneFov = _cam.fieldOfView;
        }

        _sceneStartCamPos = transform.position;

        if (forceResetAutoOffset && _offsetWasAutoComputed)
        {
            offset = Vector3.zero;
            _didComputeOffsetOnce = false;
        }

        _forceSnapThisFrame = true;
        _softSnapping = false;

        _hasFocusInit = false;
        _focusVel = Vector3.zero;
        _camSmoothVel = Vector3.zero;

        _hasLastRawFocusForTeleport = false;
        _hasPrevRawFocusForStability = false;
    }

    private IEnumerator DelayedAcquire()
    {
        yield return null;
        yield return null;

        if (enforceSceneCameraSettings)
            ApplySceneCameraSettings();

        ForceAcquirePlayerAndSnap(true);

        if (target != null)
        {
            ResetSmoothedFocusToRaw();
            _camSmoothVel = Vector3.zero;
            BeginStabilizeWindow();
            StartSettleSnapRoutine();
        }
    }

    private void LateUpdate()
    {
        int currentHandle = SceneManager.GetActiveScene().handle;
        if (currentHandle != _lastSceneHandle)
            CaptureSceneDefaultsForThisScene(true);

        MaintainTargetBinding();

        if (!HasValidTarget())
        {
            if (instantRetryWhenTargetMissing)
                ForceAcquirePlayerAndSnap(true);
            return;
        }

        EnsureOffsetInitialized();

        float dt = useUnscaledDeltaTimeForCamera ? Time.unscaledDeltaTime : Time.deltaTime;
        if (dt <= 0f) dt = 0.0001f;

        Vector3 rawFocus = GetRawFocusPoint();

        HandleTeleportAndRecovery(rawFocus);

        Vector3 focusPoint = GetProcessedFocus(rawFocus, dt);
        Vector3 desired = focusPoint + offset;

        if (avoidClipping)
            desired = ApplyClipAvoidance(focusPoint, desired);

        RunWatchdog(desired, rawFocus);

        if (_softSnapping)
        {
            UpdateSoftSnap();
            return;
        }

        if (_stabilizing)
        {
            if (enforceSceneCameraSettings)
                ApplySceneCameraSettings();

            if (_stabilizeIgnoreLeft > 0)
            {
                _stabilizeIgnoreLeft--;
                if (keepCameraStillWhileStabilizing)
                    return;
            }
            else
            {
                float stabilityDelta = _hasPrevRawFocusForStability
                    ? (rawFocus - _prevRawFocusForStability).magnitude
                    : 999f;

                _prevRawFocusForStability = rawFocus;
                _hasPrevRawFocusForStability = true;

                if (stabilityDelta <= Mathf.Max(0.0001f, stableDeltaThreshold))
                    _stableFrameCount++;
                else
                    _stableFrameCount = 0;

                bool timedOut = Time.unscaledTime >= _stabilizeTimeoutAtUnscaled;

                if (_stableFrameCount >= Mathf.Max(1, stableFramesRequired) || timedOut)
                {
                    _stabilizing = false;
                    _stableFrameCount = 0;
                    StartSoftSnap(desired, softSnapDuration);
                    return;
                }

                if (keepCameraStillWhileStabilizing)
                    return;
            }
        }

        float distSqr = (transform.position - desired).sqrMagnitude;
        bool inSpawnWindow = Time.unscaledTime < _spawnPhaseEndUnscaled;

        float snapMult = Mathf.Max(1f, initialSnapDistanceMultiplier);
        float allowedSnapDist = snapDistance * snapMult;
        float allowedSnapDistSqr = allowedSnapDist * allowedSnapDist;

        bool snapRequested =
            _forceSnapThisFrame ||
            !smoothFollow ||
            distSqr > snapDistance * snapDistance;

        if (inSpawnWindow && smoothFollow)
            snapRequested = _forceSnapThisFrame || !smoothFollow || distSqr > allowedSnapDistSqr;

        if (snapRequested && inSpawnWindow && smoothFollow && convertSpawnSnapsToSoftSnap && softSnapDuration > 0.0001f)
        {
            StartSoftSnap(desired, softSnapDuration);
            return;
        }

        if (snapRequested)
        {
            transform.position = desired;
            _forceSnapThisFrame = false;
            _camSmoothVel = Vector3.zero;
            ResetSmoothedFocusToRaw();
            return;
        }

        if (!smoothFollow)
        {
            transform.position = desired;
            return;
        }

        if (useSmoothDampForCamera)
        {
            float stXZ = Mathf.Max(0.0001f, 1f / Mathf.Max(0.0001f, smoothTime));
            float stY = dampVertical ? Mathf.Max(0.0001f, 1f / Mathf.Max(0.0001f, verticalDampTime)) : stXZ;
            float maxSpd = (maxCameraSpeed > 0f) ? maxCameraSpeed : Mathf.Infinity;

            Vector3 cur = transform.position;
            cur.x = Mathf.SmoothDamp(cur.x, desired.x, ref _camSmoothVel.x, stXZ, maxSpd, dt);
            cur.z = Mathf.SmoothDamp(cur.z, desired.z, ref _camSmoothVel.z, stXZ, maxSpd, dt);
            cur.y = Mathf.SmoothDamp(cur.y, desired.y, ref _camSmoothVel.y, stY, maxSpd, dt);
            transform.position = cur;
        }
        else
        {
            Vector3 current = transform.position;

            float tXZ = 1f - Mathf.Exp(-Mathf.Max(0f, smoothTime) * dt);
            float tY = dampVertical
                ? 1f - Mathf.Exp(-Mathf.Max(0f, verticalDampTime) * dt)
                : tXZ;

            current.x = Mathf.Lerp(current.x, desired.x, tXZ);
            current.z = Mathf.Lerp(current.z, desired.z, tXZ);
            current.y = Mathf.Lerp(current.y, desired.y, tY);

            transform.position = current;
        }
    }

    private void MaintainTargetBinding()
    {
        if (!autoFindTarget) return;

        bool needFind = !HasValidTarget() || Time.unscaledTime < _recoveryWindowEndUnscaled;

        if (!needFind && Time.unscaledTime < _nextRefindTimeUnscaled)
            return;

        _nextRefindTimeUnscaled = Time.unscaledTime + Mathf.Max(0.05f, refindInterval);

        GameObject playerObj = FindPlayerObject();
        if (playerObj == null) return;

        if (target == null || target.gameObject != playerObj || !target.gameObject.activeInHierarchy)
        {
            SetTarget(playerObj.transform, snap: true, recalcOffset: false);
            ResetSmoothedFocusToRaw();
            _camSmoothVel = Vector3.zero;
            BeginStabilizeWindow();

            if (hardSnapOnRecovery)
                ForceImmediatePositionToDesired();
        }
    }

    private GameObject FindPlayerObject()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj != null) return playerObj;

        if (!aggressiveFindPlayer) return null;

        GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < all.Length; i++)
        {
            GameObject go = all[i];
            if (go == null) continue;
            if (!go.activeInHierarchy) continue;
            if (!go.scene.IsValid()) continue;
            if (go.CompareTag(playerTag))
                return go;
        }

        return null;
    }

    private bool HasValidTarget()
    {
        return target != null && target.gameObject != null && target.gameObject.activeInHierarchy;
    }

    private void EnsureOffsetInitialized()
    {
        if (!HasValidTarget()) return;
        if (_didComputeOffsetOnce && offset != Vector3.zero) return;

        if (autoComputeOffsetIfZero && offset == Vector3.zero)
        {
            if (useDefaultIsometricOffsetIfOffsetZero)
                ForceDefaultOffsetNow();
            else
            {
                offset = _sceneStartCamPos - GetRawFocusPoint();
                _didComputeOffsetOnce = true;
                _offsetWasAutoComputed = true;
            }
        }
        else if (useDefaultIsometricOffsetIfOffsetZero && offset == Vector3.zero)
        {
            ForceDefaultOffsetNow();
        }
    }

    private void HandleTeleportAndRecovery(Vector3 rawFocus)
    {
        if (stabilizeOnTeleportJump)
        {
            if (_hasLastRawFocusForTeleport)
            {
                float jump = (rawFocus - _lastRawFocusForTeleport).magnitude;

                if (jump >= Mathf.Max(0.01f, teleportJumpDistance))
                {
                    BeginStabilizeWindow();
                    ResetSmoothedFocusToRaw();
                    _camSmoothVel = Vector3.zero;
                }

                if (recoverWhenTargetJumpsFar && jump >= Mathf.Max(teleportJumpDistance, hardRecoverJumpDistance))
                {
                    ForceAcquirePlayerAndSnap(true);

                    if (hardSnapOnRecovery)
                        ForceImmediatePositionToDesired();
                }
            }

            _lastRawFocusForTeleport = rawFocus;
            _hasLastRawFocusForTeleport = true;
        }
        else
        {
            _lastRawFocusForTeleport = rawFocus;
            _hasLastRawFocusForTeleport = true;
        }
    }

    private Vector3 GetProcessedFocus(Vector3 rawFocus, float dt)
    {
        Vector3 focusPoint = rawFocus;

        if (!smoothFocusPoint)
            return focusPoint;

        if (!_hasFocusInit)
        {
            _smoothedFocus = rawFocus;
            _focusVel = Vector3.zero;
            _hasFocusInit = true;
            return _smoothedFocus;
        }

        float smXZ = Mathf.Max(0.0001f, focusSmoothTimeXZ);
        float smY = Mathf.Max(0.0001f, focusSmoothTimeY);
        float maxSpd = (maxFocusSpeed > 0f) ? maxFocusSpeed : Mathf.Infinity;

        Vector3 current = _smoothedFocus;
        current.x = Mathf.SmoothDamp(current.x, rawFocus.x, ref _focusVel.x, smXZ, maxSpd, dt);
        current.z = Mathf.SmoothDamp(current.z, rawFocus.z, ref _focusVel.z, smXZ, maxSpd, dt);
        current.y = Mathf.SmoothDamp(current.y, rawFocus.y, ref _focusVel.y, smY, maxSpd, dt);

        _smoothedFocus = current;
        return _smoothedFocus;
    }

    private void RunWatchdog(Vector3 desired, Vector3 rawFocus)
    {
        if (!watchdogRecoverLostCamera) return;
        if (Time.unscaledTime < _nextWatchdogTimeUnscaled) return;

        _nextWatchdogTimeUnscaled = Time.unscaledTime + Mathf.Max(0.05f, watchdogInterval);

        if (!HasValidTarget())
        {
            ForceAcquirePlayerAndSnap(true);
            return;
        }

        float desiredGap = Vector3.Distance(transform.position, desired);

        if (desiredGap >= Mathf.Max(0.5f, lostFollowDistance))
        {
            GameObject playerObj = FindPlayerObject();
            if (playerObj != null && playerObj.transform != target)
            {
                SetTarget(playerObj.transform, snap: true, recalcOffset: false);
                ResetSmoothedFocusToRaw();
                _camSmoothVel = Vector3.zero;
                BeginStabilizeWindow();
            }

            if (hardSnapOnRecovery)
                ForceImmediatePositionToDesired();
            else
                ForceSnap();
        }

        if (target != null)
        {
            Vector3 currentFocus = GetRawFocusPoint();
            float playerGap = Vector3.Distance(currentFocus, rawFocus);
            if (playerGap > hardRecoverJumpDistance)
            {
                ForceAcquirePlayerAndSnap(true);
            }
        }
    }

    private void UpdateSoftSnap()
    {
        float t = (_softSnapT1 <= _softSnapT0) ? 1f : Mathf.InverseLerp(_softSnapT0, _softSnapT1, Time.unscaledTime);
        float eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        transform.position = Vector3.Lerp(_softFrom, _softTo, eased);

        if (t >= 1f)
        {
            _softSnapping = false;
            _forceSnapThisFrame = false;
            ResetSmoothedFocusToRaw();
            _camSmoothVel = Vector3.zero;
        }
    }

    private Vector3 GetRawFocusPoint()
    {
        if (!HasValidTarget()) return transform.position;
        return target.position + focusOffset;
    }

    private void ResetSmoothedFocusToRaw()
    {
        if (!HasValidTarget()) return;

        _smoothedFocus = GetRawFocusPoint();
        _focusVel = Vector3.zero;
        _hasFocusInit = true;

        _prevRawFocusForStability = _smoothedFocus;
        _hasPrevRawFocusForStability = true;
    }

    private void BeginStabilizeWindow()
    {
        _stabilizing = true;
        _stabilizeIgnoreLeft = Mathf.Max(0, postTeleportIgnoreFrames);
        _stableFrameCount = 0;
        _stabilizeTimeoutAtUnscaled = Time.unscaledTime + Mathf.Max(0.05f, stabilizeTimeoutSeconds);
        _hasPrevRawFocusForStability = false;
    }

    private Vector3 ApplyClipAvoidance(Vector3 from, Vector3 desired)
    {
        Vector3 toDesired = desired - from;
        float dist = toDesired.magnitude;
        if (dist <= 0.0001f) return desired;

        Vector3 dir = toDesired / dist;

        if (Physics.SphereCast(from, clipSphereRadius, dir, out RaycastHit hit, dist, clipMask, QueryTriggerInteraction.Ignore))
        {
            float safeDist = Mathf.Max(minDistanceFromTarget, hit.distance - clipPadding);
            Vector3 adjusted = from + dir * safeDist;

            if (Physics.CheckSphere(adjusted, clipSphereRadius, clipMask, QueryTriggerInteraction.Ignore))
                adjusted = from + dir * Mathf.Max(minDistanceFromTarget, safeDist - (clipSphereRadius + clipPadding));

            return adjusted;
        }

        return desired;
    }

    private void StartSettleSnapRoutine()
    {
        if (Time.timeScale == 0f)
        {
            ForceSnap();
            return;
        }

        if (!snapAfterSettle)
        {
            ForceSnap();
            return;
        }

        if (_settleRoutine != null)
            StopCoroutine(_settleRoutine);

        _settleRoutine = StartCoroutine(SnapWhenSettled());
    }

    private IEnumerator SnapWhenSettled()
    {
        int frames = Mathf.Max(0, settleFixedFrames);
        for (int i = 0; i < frames; i++)
            yield return null;

        if (!HasValidTarget()) yield break;

        if (enforceSceneCameraSettings)
            ApplySceneCameraSettings();

        BeginStabilizeWindow();
    }

    public void RecalculateOffset()
    {
        if (HasValidTarget())
        {
            offset = transform.position - GetRawFocusPoint();
            _didComputeOffsetOnce = true;
            _offsetWasAutoComputed = true;
        }
    }

    public void ForceSnap()
    {
        _forceSnapThisFrame = true;
    }

    public void SetTarget(Transform newTarget, bool snap = true, bool recalcOffset = false)
    {
        target = newTarget;

        if (recalcOffset)
            RecalculateOffset();

        if (snap)
            ForceSnap();
    }

    public void ClearTarget()
    {
        target = null;
    }

    private void ForceDefaultOffsetNow()
    {
        offset = defaultIsometricOffset;
        _didComputeOffsetOnce = true;
        _offsetWasAutoComputed = true;
    }

    public void ForceAcquirePlayerAndSnap(bool recalcOffsetIfZero = true)
    {
        GameObject playerObj = FindPlayerObject();
        if (playerObj == null) return;

        if (recalcOffsetIfZero && autoComputeOffsetIfZero && offset == Vector3.zero && !_didComputeOffsetOnce)
        {
            if (useDefaultIsometricOffsetIfOffsetZero)
                ForceDefaultOffsetNow();
            else
            {
                target = playerObj.transform;
                offset = _sceneStartCamPos - GetRawFocusPoint();
                _didComputeOffsetOnce = true;
                _offsetWasAutoComputed = true;
            }
        }

        SetTarget(playerObj.transform, snap: true, recalcOffset: false);

        ResetSmoothedFocusToRaw();
        _camSmoothVel = Vector3.zero;
        BeginStabilizeWindow();

        if (hardSnapOnRecovery)
            ForceImmediatePositionToDesired();
        else
            ForceSnap();
    }

    private void ForceImmediatePositionToDesired()
    {
        if (!HasValidTarget()) return;

        EnsureOffsetInitialized();

        Vector3 rawFocus = GetRawFocusPoint();
        Vector3 focusPoint = smoothFocusPoint ? rawFocus : rawFocus;
        Vector3 desired = focusPoint + offset;

        if (avoidClipping)
            desired = ApplyClipAvoidance(focusPoint, desired);

        transform.position = desired;
        _softSnapping = false;
        _forceSnapThisFrame = false;
        ResetSmoothedFocusToRaw();
        _camSmoothVel = Vector3.zero;

        if (enforceSceneCameraSettings)
            ApplySceneCameraSettings();
    }

    private void StartSoftSnap(Vector3 desired, float duration)
    {
        _softSnapping = true;
        _softFrom = transform.position;
        _softTo = desired;

        float d = Mathf.Max(0.01f, duration);
        _softSnapT0 = Time.unscaledTime;
        _softSnapT1 = _softSnapT0 + d;

        _forceSnapThisFrame = false;
    }

    private void StartEnforceRoutine()
    {
        if (_enforceRoutine != null) StopCoroutine(_enforceRoutine);
        _enforceRoutine = StartCoroutine(EnforceForAFewFrames());
    }

    private IEnumerator EnforceForAFewFrames()
    {
        int frames = Mathf.Max(0, enforceFramesAfterEnable);

        ApplySceneCameraSettings();
        yield return null;

        for (int i = 0; i < frames; i++)
        {
            ApplySceneCameraSettings();
            yield return null;
        }
    }

    public void ApplySceneCameraSettings()
    {
        if (!enforceSceneCameraSettings) return;

        if (enforceRotation)
            transform.rotation = _sceneRotation;

        if (enforceProjection && _cam != null)
        {
            _cam.orthographic = _sceneIsOrtho;

            if (_sceneIsOrtho)
                _cam.orthographicSize = _sceneOrthoSize;
            else
                _cam.fieldOfView = _sceneFov;
        }
    }

    private void OnValidate()
    {
        if (smoothTime < 0f) smoothTime = 0f;
        if (verticalDampTime < 0f) verticalDampTime = 0f;
        if (snapDistance < 0f) snapDistance = 0f;
        if (refindInterval < 0.05f) refindInterval = 0.05f;
        if (watchdogInterval < 0.05f) watchdogInterval = 0.05f;
        if (clipSphereRadius < 0.01f) clipSphereRadius = 0.01f;
        if (minDistanceFromTarget < 0f) minDistanceFromTarget = 0f;
        if (clipPadding < 0f) clipPadding = 0f;
        if (settleFixedFrames < 0) settleFixedFrames = 0;
        if (enforceFramesAfterEnable < 0) enforceFramesAfterEnable = 0;

        if (initialNoSnapSeconds < 0f) initialNoSnapSeconds = 0f;
        if (initialSnapDistanceMultiplier < 1f) initialSnapDistanceMultiplier = 1f;
        if (softSnapDuration < 0f) softSnapDuration = 0f;

        if (focusSmoothTimeXZ < 0.0001f) focusSmoothTimeXZ = 0.0001f;
        if (focusSmoothTimeY < 0.0001f) focusSmoothTimeY = 0.0001f;
        if (maxFocusSpeed < 0f) maxFocusSpeed = 0f;
        if (maxCameraSpeed < 0f) maxCameraSpeed = 0f;

        if (teleportJumpDistance < 0.01f) teleportJumpDistance = 0.01f;
        if (hardRecoverJumpDistance < 0.01f) hardRecoverJumpDistance = 0.01f;
        if (postTeleportIgnoreFrames < 0) postTeleportIgnoreFrames = 0;
        if (stableFramesRequired < 1) stableFramesRequired = 1;
        if (stableDeltaThreshold < 0.0001f) stableDeltaThreshold = 0.0001f;
        if (stabilizeTimeoutSeconds < 0.05f) stabilizeTimeoutSeconds = 0.05f;
        if (lostFollowDistance < 0.25f) lostFollowDistance = 0.25f;
        if (repeatedRecoveryWindowAfterSceneLoad < 0f) repeatedRecoveryWindowAfterSceneLoad = 0f;
    }
}