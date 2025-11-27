using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraTravelAndZoom : MonoBehaviour
{
    public enum CameraState { Orbiting, Zooming, Traveling, Focused }

    [Header("Refs")]
    public Transform target; // planeta
    
    [Header("Zoom Settings")]
    public float baseExtraMargin = 2f; // Margen base
    public float poleExtraMargin = 0.5f; // Margen más pequeño para polos
    public float maxDistance = 500f;
    public float zoomSpeed = 10f;

    [Header("Travel settings")]
    public float travelDuration = 1.6f;
    public float tiltAngle = 20f;
    public float heightAboveSurface = 0.2f;

    [Header("Pole Zoom Adjustment")]
    [Range(0.7f, 0.95f)]
    public float poleHeightReduction = 0.85f; // 85% de reducción en polos
    [Range(0.02f, 0.08f)]
    public float minHeightFactor = 0.03f; // 3% del radio como mínima

    public CameraState State { get; private set; } = CameraState.Orbiting;

    public float CurrentDistance { get; private set; }
    public float MinDistance { get; private set; }

    public event Action OnReachedMinDistance;
    public event Action OnLeftMinDistance;
    public event Action<float> OnZoomChanged;
    public event Action OnTravelStarted;
    public event Action OnTravelCompleted;
    public event Action OnTravelCanceled;

    private Coroutine travelCoroutine;
    private bool isLocked = false;
    private Vector3 initialDirection;
    private Quaternion initialRotation;
    private float initialCameraDistance;
    private float previousDistance;
    private bool wasInsideMin = false;
    const float EPS = 0.001f;

    // ✅ NUEVAS VARIABLES: Guardar posición y rotación iniciales absolutas
    private Vector3 initialCameraPosition;
    private Quaternion initialCameraRotation;

    void Start()
    {
        if (target == null)
        {
            Debug.LogError("[CameraTravelAndZoom] Asigna el target (planeta) en el inspector.");
            enabled = false;
            return;
        }

        // ✅ Inicializar con margen base
        MinDistance = GetPlanetRadius(target) + baseExtraMargin;
        CurrentDistance = Vector3.Distance(transform.position, target.position);
        initialCameraDistance = CurrentDistance;
        previousDistance = CurrentDistance;
        initialDirection = (transform.position - target.position).normalized;
        initialRotation = transform.rotation;

        // ✅ GUARDAR POSICIÓN Y ROTACIÓN INICIALES ABSOLUTAS
        initialCameraPosition = transform.position;
        initialCameraRotation = transform.rotation;

        Debug.Log($"[CameraTravelAndZoom] Posición inicial cámara: {initialCameraPosition}");
        Debug.Log($"[CameraTravelAndZoom] Rotación inicial cámara: {initialCameraRotation.eulerAngles}");
        Debug.Log($"[CameraTravelAndZoom] Distancia inicial: {initialCameraDistance}");
    }

    void Update()
    {
        if (isLocked || State == CameraState.Traveling) return;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > EPS)
        {
            CurrentDistance -= scroll * zoomSpeed;
        }

        if (Input.touchCount == 2)
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);
            Vector2 prevPos0 = t0.position - t0.deltaPosition;
            Vector2 prevPos1 = t1.position - t1.deltaPosition;
            float prevMag = (prevPos0 - prevPos1).magnitude;
            float currentMag = (t0.position - t1.position).magnitude;
            float diff = currentMag - prevMag;
            CurrentDistance -= diff * (zoomSpeed * 0.01f);
        }

        // ✅ CALCULAR MARGEN DINÁMICO
        Vector3 currentCameraDir = (transform.position - target.position).normalized;
        float dynamicExtraMargin = GetDynamicExtraMargin(currentCameraDir);
        
        // ✅ USAR MARGEN DINÁMICO para los límites
        float dynamicMinDistance = GetPlanetRadius(target) + dynamicExtraMargin;
        CurrentDistance = Mathf.Clamp(CurrentDistance, dynamicMinDistance, maxDistance);
        
        transform.position = target.position + initialDirection * CurrentDistance;
        transform.rotation = initialRotation;

        if (Mathf.Abs(CurrentDistance - previousDistance) > 0.0001f)
        {
            OnZoomChanged?.Invoke(CurrentDistance);
            previousDistance = CurrentDistance;
        }

        bool nowInside = CurrentDistance <= dynamicMinDistance + 0.01f;
        if (nowInside && !wasInsideMin)
        {
            wasInsideMin = true;
            OnReachedMinDistance?.Invoke();
        }
        else if (!nowInside && wasInsideMin)
        {
            wasInsideMin = false;
            OnLeftMinDistance?.Invoke();
        }
    }

    // ✅ Calcular extraMargin dinámico basado en latitud
    private float GetDynamicExtraMargin(Vector3 cameraDirection)
    {
        float latitude = CalculateLatitude(cameraDirection);
        float latitudeFactor = Mathf.Clamp01(latitude / 90f);
        
        // En polos, usar margen más pequeño para permitir más acercamiento
        return Mathf.Lerp(baseExtraMargin, poleExtraMargin, latitudeFactor);
    }

    public void StartTravelTo(Vector3 poiWorldPosition, float? overrideHeightAboveSurface = null, float? overrideDuration = null, float? overrideTilt = null)
    {
        float finalHeight = overrideHeightAboveSurface ?? heightAboveSurface;
        float duration = overrideDuration ?? travelDuration;
        float tilt = overrideTilt ?? tiltAngle;

        if (travelCoroutine != null)
            StopCoroutine(travelCoroutine);

        travelCoroutine = StartCoroutine(TravelToPOICoroutine(poiWorldPosition, finalHeight, duration, tilt));
    }

    public void CancelTravel()
    {
        if (travelCoroutine != null)
        {
            StopCoroutine(travelCoroutine);
            travelCoroutine = null;
            State = CameraState.Orbiting;
            isLocked = false;
            OnTravelCanceled?.Invoke();
        }
    }

    // ✅ Función de easing mejorada para transición más suave
    private float EaseInOutCubic(float x)
    {
        return x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;
    }

    private IEnumerator TravelToPOICoroutine(Vector3 poiWorldPos, float heightAboveSurface, float duration, float tiltDeg)
    {
        State = CameraState.Traveling;
        isLocked = true;
        OnTravelStarted?.Invoke();

        Vector3 center = target.position;
        float planetRadius = GetPlanetRadius(target);
        
        Vector3 poiDir = (poiWorldPos - center).normalized;
        
        // ✅ NUEVO: Calcular latitud y ajustar altura dinámicamente
        float latitude = CalculateLatitude(poiDir);
        float adjustedHeight = CalculateAdjustedHeight(heightAboveSurface, latitude, planetRadius);
        
        float endDistFromCenter = planetRadius + adjustedHeight;

        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        float startDist = (startPos - center).magnitude;
        Vector3 startDir = (startPos - center).normalized;

        Vector3 endPos = center + poiDir * endDistFromCenter;
        
        Vector3 lookDirection = (center - endPos).normalized;
        Vector3 surfaceNormal = poiDir;
        
        Vector3 worldUp = Vector3.up;
        if (Mathf.Abs(Vector3.Dot(surfaceNormal, worldUp)) > 0.9f)
        {
            worldUp = Vector3.forward;
        }
        Vector3 cameraRight = Vector3.Cross(surfaceNormal, worldUp).normalized;
        Vector3 cameraUp = Vector3.Cross(cameraRight, surfaceNormal).normalized;
        
        Quaternion endRotOrtho = Quaternion.LookRotation(lookDirection, cameraUp);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float s = Mathf.Clamp01(elapsed / duration);
            float e = EaseInOutCubic(s);

            Vector3 currentPos = Vector3.Lerp(startPos, endPos, e);
            Quaternion currentRot = Quaternion.Slerp(startRot, endRotOrtho, e);

            transform.position = currentPos;
            transform.rotation = currentRot;

            yield return null;
        }

        // Aseguramos posición final exacta
        if (Vector3.Distance(transform.position, endPos) > 0.01f)
        {
            transform.position = endPos;
        }
        if (Quaternion.Angle(transform.rotation, endRotOrtho) > 0.1f)
        {
            transform.rotation = endRotOrtho;
        }

        State = CameraState.Focused;

        yield return new WaitForEndOfFrame();
        RefreshInitialCameraState();
        yield return new WaitForSeconds(0.05f);
        isLocked = false;

        OnTravelCompleted?.Invoke();
    }

    // ✅ NUEVO: Calcular latitud del POI (0° en ecuador, 90° en polos)
    private float CalculateLatitude(Vector3 direction)
    {
        // Convertir dirección a latitud (0 a 90 grados desde ecuador)
        float latitude = Mathf.Abs(Mathf.Asin(direction.y) * Mathf.Rad2Deg);
        return Mathf.Clamp(latitude, 0f, 90f);
    }

    // ✅ SOLUCIÓN: Misma distancia física, compensación visual para polos
    private float CalculateAdjustedHeight(float baseHeight, float latitude, float planetRadius)
    {
        // ✅ USAR SIEMPRE LA MISMA ALTURA para todos los puntos
        float adjustedHeight = baseHeight;
        
        // ✅ COMPENSACIÓN: En polos, reducir altura para compensar perspectiva
        float latitudeFactor = Mathf.Clamp01(latitude / 90f);
        
        // A mayor latitud, más reducción para lograr misma sensación visual
        float compensationFactor = Mathf.Pow(latitudeFactor, 0.7f);
        float heightCompensation = baseHeight * compensationFactor * 0.6f; // 60% de compensación
        
        adjustedHeight = baseHeight - heightCompensation;
        
        // ✅ ALTURA MÍNIMA DE SEGURIDAD
        float minHeight = planetRadius * 0.02f;
        adjustedHeight = Mathf.Max(adjustedHeight, minHeight);
        
        Debug.Log($"[Camera] Latitud: {latitude:F1}° - Altura compensada: {adjustedHeight:F4}");
        
        return adjustedHeight;
    }

    private float GetPlanetRadius(Transform planet)
    {
        Renderer rend = planet.GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            Vector3 ext = rend.bounds.extents;
            return Mathf.Max(ext.x, Mathf.Max(ext.y, ext.z));
        }
        return Mathf.Max(planet.localScale.x, Mathf.Max(planet.localScale.y, planet.localScale.z)) * 0.5f;
    }

    public void RefreshInitialCameraState()
    {
        initialDirection = (transform.position - target.position).normalized;
        initialRotation = transform.rotation;
        CurrentDistance = Vector3.Distance(transform.position, target.position);
        previousDistance = CurrentDistance;

        // ✅ Recalcula MinDistance con margen dinámico
        Vector3 currentCameraDir = (transform.position - target.position).normalized;
        float dynamicExtraMargin = GetDynamicExtraMargin(currentCameraDir);
        float recalculatedMin = GetPlanetRadius(target) + dynamicExtraMargin;
        MinDistance = Mathf.Min(recalculatedMin, CurrentDistance);

        // Mantener el estado wasInsideMin correcto
        wasInsideMin = CurrentDistance <= MinDistance + 0.01f;
    }

    public void RecalculateMinDistance()
    {
        // ✅ Recalcular con margen dinámico
        Vector3 currentCameraDir = (transform.position - target.position).normalized;
        float dynamicExtraMargin = GetDynamicExtraMargin(currentCameraDir);
        MinDistance = GetPlanetRadius(target) + dynamicExtraMargin;
    }

    public void SetLocked(bool locked)
    {
        isLocked = locked;
    }

    // ✅ MÉTODO DE RESET CORREGIDO: Ahora vuelve exactamente a la posición y rotación iniciales
    public void ResetToInitialState(float duration = 2f)
    {
        if (travelCoroutine != null)
            StopCoroutine(travelCoroutine);

        travelCoroutine = StartCoroutine(ResetCameraCoroutine(duration));
    }

    private IEnumerator ResetCameraCoroutine(float duration)
    {
        State = CameraState.Traveling;
        isLocked = true;

        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        
        Debug.Log($"[CameraReset] Iniciando reset:");
        Debug.Log($"[CameraReset] Desde: {startPos}");
        Debug.Log($"[CameraReset] Hacia: {initialCameraPosition}");
        Debug.Log($"[CameraReset] Rotación actual: {startRot.eulerAngles}");
        Debug.Log($"[CameraReset] Rotación inicial: {initialCameraRotation.eulerAngles}");

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / duration;
            float smoothProgress = EaseInOutCubic(progress);

            // ✅ INTERPOLAR DIRECTAMENTE A POSICIÓN Y ROTACIÓN INICIALES
            transform.position = Vector3.Lerp(startPos, initialCameraPosition, smoothProgress);
            transform.rotation = Quaternion.Slerp(startRot, initialCameraRotation, smoothProgress);

            yield return null;
        }

        // ✅ POSICIÓN Y ROTACIÓN FINAL EXACTA
        transform.position = initialCameraPosition;
        transform.rotation = initialCameraRotation;

        // Restaurar estado
        RefreshInitialCameraState();
        State = CameraState.Orbiting;
        isLocked = false;
        
        travelCoroutine = null;
        
        Debug.Log("[CameraTravelAndZoom] Reset completado - Cámara en posición inicial exacta");
    }

    // ✅ NUEVO: Método para debug de valores iniciales
    public void DebugInitialValues()
    {
        Debug.Log($"=== VALORES INICIALES CÁMARA ===");
        Debug.Log($"Posición: {initialCameraPosition}");
        Debug.Log($"Rotación: {initialCameraRotation.eulerAngles}");
        Debug.Log($"Distancia: {initialCameraDistance}");
        Debug.Log($"Dirección: {initialDirection}");
    }

    // ✅ NUEVO: Forzar reset inmediato (sin animación)
    public void ForceResetToInitial()
    {
        if (travelCoroutine != null)
            StopCoroutine(travelCoroutine);

        transform.position = initialCameraPosition;
        transform.rotation = initialCameraRotation;
        RefreshInitialCameraState();
        State = CameraState.Orbiting;
        isLocked = false;

        Debug.Log("[CameraTravelAndZoom] Reset inmediato completado");
    }
}