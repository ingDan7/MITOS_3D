using UnityEngine;

public class UniverseController : MonoBehaviour
{
    [Header("Controladores")]
    public PlanetController planetController;
    public SkyboxController skyboxController;

    [Header("Configuración Sincronizada")]
    public bool syncRotation = true;
    public float skyboxToPlanetRatio = 0.1f; // Skybox gira más lento

    void Update()
    {
        if (syncRotation && planetController != null && skyboxController != null)
        {
            // Sincronizar estado de rotación automática
            skyboxController.SetAutoRotate(planetController.isAutoRotating);
            
            // Sincronizar bloqueo de input
            skyboxController.SetInputBlocked(planetController.InputBlocked);
        }
    }

    // ✅ RESET COMPLETO DEL UNIVERSO (SOLO PLANETA)
    public void MasterUniverseReset()
    {
        if (planetController != null)
            planetController.MasterReset();
            
        // ❌ EL SKYBOX YA NO TIENE RESET
        // if (skyboxController != null)
        //    skyboxController.ResetSkybox(); // ESTE MÉTODO YA NO EXISTE
    }

    // ✅ TOGGLE ROTACIÓN AUTOMÁTICA PARA AMBOS
    public void ToggleAutoRotateBoth()
    {
        if (planetController != null)
            planetController.ToggleAutoRotateButton();
            
        if (skyboxController != null)
            skyboxController.ToggleAutoRotate();
    }

    // ✅ SINCRONIZAR VELOCIDADES
    public void SetSyncSpeed(float planetSpeed)
    {
        if (planetController != null)
            planetController.autoRotateSpeed = planetSpeed;
            
        if (skyboxController != null && syncRotation)
            skyboxController.SetRotationSpeed(planetSpeed * skyboxToPlanetRatio);
    }

    // ✅ NUEVO MÉTODO: SINCRONIZAR ROTACIÓN MANUAL
    public void SyncManualRotation(float planetManualSpeed)
    {
        if (skyboxController != null && syncRotation)
            skyboxController.SetManualRotationSpeed(planetManualSpeed * skyboxToPlanetRatio);
    }

    // ✅ NUEVO MÉTODO: TOGGLE SINCRONIZACIÓN
    public void ToggleSync()
    {
        syncRotation = !syncRotation;
        Debug.Log("[UniverseController] Sincronización: " + (syncRotation ? "ON" : "OFF"));
    }
}