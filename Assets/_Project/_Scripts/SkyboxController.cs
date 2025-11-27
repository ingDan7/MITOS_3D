using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

public class SkyboxController : MonoBehaviour
{
    [Header("Referencias Skybox")]
    public Material skyboxMaterial;
    public Transform cameraTransform;
    
    [Header("Rotación Manual")]
    public float rotationSpeed = 50f;
    
    [Header("Rotación Automática")]
    public float autoRotateSpeed = 5f;

    private bool isAutoRotating = true;
    [SerializeField] private bool userInteracting = false;
    public bool InputBlocked = false;

    private Vector2 lastMousePos;

    void Start()
    {
        // Obtener cámara automáticamente
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        // Obtener material de skybox automáticamente
        if (skyboxMaterial == null)
            skyboxMaterial = RenderSettings.skybox;

        if (skyboxMaterial == null)
        {
            Debug.LogError("[SkyboxController] No se encontró material de skybox en RenderSettings");
            return;
        }

        Debug.Log($"[SkyboxController] Material skybox: {skyboxMaterial.name}");
    }

    void Update()
    {
        if (skyboxMaterial == null) return;

        // Rotación automática
        if (isAutoRotating && !InputBlocked)
        {
            float currentRotation = skyboxMaterial.GetFloat("_Rotation");
            currentRotation += autoRotateSpeed * Time.deltaTime;
            currentRotation %= 360f;
            skyboxMaterial.SetFloat("_Rotation", currentRotation);
        }

        if (InputBlocked) return;

        // Input con mouse
        if (Input.GetMouseButtonDown(0) && !IsPointerOverUIObject())
        {
            userInteracting = true;
            if (isAutoRotating) isAutoRotating = false;
            lastMousePos = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(0))
            userInteracting = false;

        if (Input.GetMouseButton(0) && userInteracting && !IsPointerOverUIObject())
            RotateSkyboxManual();

        // Input con touch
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
                float rotationAmount = -delta.x * rotationSpeed * Time.deltaTime;
                
                float currentRotation = skyboxMaterial.GetFloat("_Rotation");
                currentRotation += rotationAmount;
                currentRotation %= 360f;
                skyboxMaterial.SetFloat("_Rotation", currentRotation);
            }
        }
    }

    private void RotateSkyboxManual()
    {
        Vector2 currentMousePos = Input.mousePosition;
        Vector2 delta = currentMousePos - lastMousePos;
        lastMousePos = currentMousePos;

        float rotationAmount = -delta.x * rotationSpeed * Time.deltaTime;
        
        float currentRotation = skyboxMaterial.GetFloat("_Rotation");
        currentRotation += rotationAmount;
        currentRotation %= 360f;
        skyboxMaterial.SetFloat("_Rotation", currentRotation);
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

    // ✅ MÉTODOS PÚBLICOS PARA CONTROL
    public void ToggleAutoRotate()
    {
        isAutoRotating = !isAutoRotating;
        Debug.Log("[SkyboxController] Rotación automática: " + (isAutoRotating ? "ON" : "OFF"));
    }

    public void SetAutoRotate(bool on)
    {
        isAutoRotating = on;
    }

    public void SetRotationSpeed(float speed)
    {
        autoRotateSpeed = speed;
    }

    public void SetManualRotationSpeed(float speed)
    {
        rotationSpeed = speed;
    }

    public void SetInputBlocked(bool blocked)
    {
        InputBlocked = blocked;
        if (blocked) userInteracting = false;
    }

    // ✅ MÉTODO PARA DEBUG
    public void DebugSkyboxInfo()
    {
        if (skyboxMaterial == null) return;
        
        float currentRotation = skyboxMaterial.GetFloat("_Rotation");
        Debug.Log($"=== SKYBOX INFO ===");
        Debug.Log($"Material: {skyboxMaterial.name}");
        Debug.Log($"Rotación actual: {currentRotation}°");
        Debug.Log($"Rotación automática: {isAutoRotating}");
        Debug.Log($"Velocidad auto: {autoRotateSpeed}");
        Debug.Log($"Input bloqueado: {InputBlocked}");
    }
}