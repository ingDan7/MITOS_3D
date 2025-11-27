

using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

public class PlanetController : MonoBehaviour
{
    [Header("Referencias Maestras")]
    public Transform cameraTransform;
    public Transform planetTransform;
    public POIManager poiManager;
    [Header("Dejar vacío - se detecta automáticamente")]
    public CameraTravelAndZoom cameraController;

    

    [Header("Reset Settings")]
    public float resetDuration = 2f;

    [Header("Rotación manual")]
    public float rotationSpeed = 100f;

    [Header("Rotación automática")]
    public float autoRotateSpeed = 10f;

    [SerializeField] public bool isAutoRotating = true;
    [SerializeField] private bool userInteracting = false;
    public bool InputBlocked = false;

    // ✅ GUARDAR POSICIÓN Y ROTACIÓN INICIAL DEL PLANETA
    private Vector3 initialPlanetPosition;
    private Quaternion initialPlanetRotation;
    private Vector3 initialCameraPosition;
    private Quaternion initialCameraRotation;
    private float initialCameraDistance;
    private Vector2 lastMousePos;

    private Coroutine resetCoroutine;

    void Start()
    {
        // OBTENER CameraTravelAndZoom AUTOMÁTICAMENTE
        if (cameraController == null)
        {
            cameraController = FindObjectOfType<CameraTravelAndZoom>();
            if (cameraController != null)
            {
                Debug.Log("[PlanetController] CameraTravelAndZoom encontrado automáticamente");
            }
            else
            {
                Debug.LogError("[PlanetController] No se encontró CameraTravelAndZoom en la escena");
            }
        }

        if (planetTransform == null) planetTransform = transform;
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

        // ✅ GUARDAR POSICIÓN Y ROTACIÓN INICIAL ABSOLUTA
        initialPlanetPosition = planetTransform.position;
        initialPlanetRotation = planetTransform.rotation;

        if (cameraTransform != null)
        {
            initialCameraPosition = cameraTransform.position;
            initialCameraRotation = cameraTransform.rotation;
            initialCameraDistance = Vector3.Distance(cameraTransform.position, planetTransform.position);
        }

        Debug.Log($"[PlanetController] Posición inicial planeta: {initialPlanetPosition}");
        Debug.Log($"[PlanetController] Rotación inicial planeta: {initialPlanetRotation.eulerAngles}");
    }

    void Update()
    {
        if (resetCoroutine != null) return;

        if (isAutoRotating && !InputBlocked)
            planetTransform.Rotate(Vector3.up, autoRotateSpeed * Time.deltaTime, Space.World);

        if (InputBlocked) return;

        if (Input.GetMouseButtonDown(0) && !IsPointerOverUIObject())
        {
            userInteracting = true;
            if (isAutoRotating) isAutoRotating = false;
            lastMousePos = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(0))
            userInteracting = false;

        if (Input.GetMouseButton(0) && userInteracting && !IsPointerOverUIObject())
            RotatePlanetManual();

        // Touch input
        if (Input.touchCount == 1 && !IsPointerOverUIObject())
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                userInteracting = true;
                if (isAutoRotating) isAutoRotating = false;
                lastMousePos = touch.position;
            }
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                userInteracting = false;
            }

            if (touch.phase == TouchPhase.Moved && userInteracting)
            {
                Vector2 delta = touch.deltaPosition;
                float rotX = delta.y * rotationSpeed * Time.deltaTime;
                float rotY = -delta.x * rotationSpeed * Time.deltaTime;
                planetTransform.Rotate(cameraTransform.up, rotY, Space.World);
                planetTransform.Rotate(cameraTransform.right, rotX, Space.World);
            }
        }
    }

    // RESET MAESTRO - Coordina todos los sistemas
    public void MasterReset()
    {
        if (resetCoroutine != null)
            StopCoroutine(resetCoroutine);

        resetCoroutine = StartCoroutine(MasterResetCoroutine());
    }

    private IEnumerator MasterResetCoroutine()
    {
        Debug.Log("[MasterReset] Iniciando reset completo del sistema...");
        
        // 1. BLOQUEAR TODO
        InputBlocked = true;
        isAutoRotating = false;
        
        if (cameraController != null)
        {
            cameraController.SetLocked(true);
        }

        // 2. LIMPIAR POIs
        if (poiManager != null)
        {
            poiManager.ClearSecondaryPOIs();
            poiManager.HidePOIs();
            // ✅ RESETEAR POSICIONES DE POIs
            poiManager.ResetPOIPositions();
        }

        // 3. RESET CAMARA
        if (cameraController != null)
        {
            Debug.Log("[MasterReset] Usando CameraTravelAndZoom para reset...");
            cameraController.ResetToInitialState(resetDuration);
            yield return new WaitForSeconds(resetDuration * 0.8f);
        }
        else
        {
            Debug.Log("[MasterReset] Usando reset manual de cámara...");
            yield return StartCoroutine(ResetCameraManual());
        }

        // 4. RESET PLANETA (POSICIÓN Y ROTACIÓN)
        yield return StartCoroutine(ResetPlanetPositionAndRotation());

        // 5. ESPERAR 
        yield return new WaitForSeconds(0.5f);

        // 6. MOSTRAR POIs PRINCIPALES
        if (poiManager != null)
        {
            yield return new WaitForEndOfFrame();
            poiManager.ShowPOIs();
        }

        // 7. RESTAURAR CONTROL
        InputBlocked = false;
        isAutoRotating = true;
        
        if (cameraController != null)
            cameraController.SetLocked(false);

        resetCoroutine = null;
        
        Debug.Log("[MasterReset] Reset completo terminado");
    }

    private IEnumerator ResetCameraManual()
    {
        if (cameraTransform == null) yield break;

        Vector3 startPos = cameraTransform.position;
        Quaternion startRot = cameraTransform.rotation;

        float elapsed = 0f;
        while (elapsed < resetDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / resetDuration;
            float smoothProgress = EaseInOutCubic(progress);

            cameraTransform.position = Vector3.Lerp(startPos, initialCameraPosition, smoothProgress);
            cameraTransform.rotation = Quaternion.Slerp(startRot, initialCameraRotation, smoothProgress);

            yield return null;
        }

        cameraTransform.position = initialCameraPosition;
        cameraTransform.rotation = initialCameraRotation;
    }

    // ✅ NUEVO: Reset tanto POSICIÓN como ROTACIÓN del planeta
    private IEnumerator ResetPlanetPositionAndRotation()
    {
        Vector3 startPlanetPos = planetTransform.position;
        Quaternion startPlanetRot = planetTransform.rotation;
        
        Debug.Log($"[ResetPlanet] Posición actual: {startPlanetPos} -> Posición inicial: {initialPlanetPosition}");
        Debug.Log($"[ResetPlanet] Rotación actual: {startPlanetRot.eulerAngles} -> Rotación inicial: {initialPlanetRotation.eulerAngles}");

        float elapsed = 0f;
        while (elapsed < resetDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / resetDuration;
            float smoothProgress = EaseInOutCubic(progress);

            // ✅ INTERPOLAR POSICIÓN Y ROTACIÓN
            planetTransform.position = Vector3.Lerp(startPlanetPos, initialPlanetPosition, smoothProgress);
            planetTransform.rotation = Quaternion.Slerp(startPlanetRot, initialPlanetRotation, smoothProgress);

            yield return null;
        }

        // ✅ POSICIÓN Y ROTACIÓN FINAL EXACTA
        planetTransform.position = initialPlanetPosition;
        planetTransform.rotation = initialPlanetRotation;
        
        Debug.Log($"[ResetPlanet] Planeta resetado a posición inicial: {planetTransform.position}");
    }

    private float EaseInOutCubic(float x)
    {
        return x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;
    }

    private void RotatePlanetManual()
    {
        if (cameraTransform == null) return;

        Vector2 currentMousePos = Input.mousePosition;
        Vector2 delta = currentMousePos - lastMousePos;
        lastMousePos = currentMousePos;

        float rotX = delta.y * rotationSpeed * Time.deltaTime;
        float rotY = -delta.x * rotationSpeed * Time.deltaTime;

        planetTransform.Rotate(cameraTransform.up, rotY, Space.World);
        planetTransform.Rotate(cameraTransform.right, rotX, Space.World);
    }

    private bool IsPointerOverUIObject()
    {
        if (EventSystem.current == null) return false;
        PointerEventData eventData = new PointerEventData(EventSystem.current);
        eventData.position = new Vector2(Input.mousePosition.x, Input.mousePosition.y);
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        return results.Count > 0;
    }

    // ✅ MÉTODO PARA FORZAR RESET INMEDIATO (sin animación)
    public void ForceResetToInitial()
    {
        if (resetCoroutine != null)
            StopCoroutine(resetCoroutine);

        // Reset inmediato sin animación
        planetTransform.position = initialPlanetPosition;
        planetTransform.rotation = initialPlanetRotation;
        
        if (cameraTransform != null)
        {
            cameraTransform.position = initialCameraPosition;
            cameraTransform.rotation = initialCameraRotation;
        }

        if (poiManager != null)
        {
            poiManager.ResetPOIPositions();
            poiManager.ClearSecondaryPOIs();
            poiManager.HidePOIs();
            StartCoroutine(DelayedShowPOIs());
        }

        Debug.Log("[ForceReset] Reset inmediato completado");
    }

    private IEnumerator DelayedShowPOIs()
    {
        yield return new WaitForEndOfFrame();
        if (poiManager != null)
            poiManager.ShowPOIs();
    }

    // Método para debug
    public void CheckCameraController()
    {
        if (cameraController == null)
        {
            cameraController = FindObjectOfType<CameraTravelAndZoom>();
        }
        Debug.Log($"CameraController encontrado: {cameraController != null}");
    }

    // ✅ MÉTODO PARA VER VALORES INICIALES
    public void DebugInitialValues()
    {
        Debug.Log($"=== VALORES INICIALES ===");
        Debug.Log($"Planeta - Posición: {initialPlanetPosition}");
        Debug.Log($"Planeta - Rotación: {initialPlanetRotation.eulerAngles}");
        Debug.Log($"Cámara - Posición: {initialCameraPosition}");
        Debug.Log($"Cámara - Rotación: {initialCameraRotation.eulerAngles}");
        Debug.Log($"Cámara - Distancia: {initialCameraDistance}");
    }

    public void ToggleAutoRotateButton()
    {
        isAutoRotating = !isAutoRotating;
        Debug.Log("Rotación automática: " + (isAutoRotating ? "ON" : "OFF"));
    }

    public void SetAutoRotate(bool on)
    {
        isAutoRotating = on;
    }

    public void SetInputBlocked(bool blocked)
    {
        InputBlocked = blocked;
        if (blocked) userInteracting = false;
    }
}
