using UnityEngine;
using System.Collections.Generic;

public class POIManager : MonoBehaviour
{
    [Header("Referencias")]
    public CameraTravelAndZoom travelController;
    public Transform planetTransform;

    [Header("Prefabs de POI")]
    [Tooltip("Prefabs para los POIs principales")]
    public GameObject[] mainPrefabs;

    [Header("Configuración de POIs")]
    public float poiDistanceThreshold = 20f;
    public Transform[] poiPositions;
    
    [Header("Ajustes de Visualización")]
    [Tooltip("Offset relativo al radio del planeta (ej: 0.01 = 1% del radio)")]
    public float poiOffsetFromSurface = 0.01f;
    
    private List<GameObject> spawnedPOIs = new List<GameObject>();
    private List<GameObject> spawnedSecondaryPOIs = new List<GameObject>();
    private bool poisVisible = false;

    // ✅ Guardar las posiciones locales iniciales relativas al planeta
    private Vector3[] initialLocalPositions;

    void Start()
    {
        // ✅ GUARDAR POSICIONES LOCALES INICIALES
        if (poiPositions != null && poiPositions.Length > 0 && planetTransform != null)
        {
            initialLocalPositions = new Vector3[poiPositions.Length];
            for (int i = 0; i < poiPositions.Length; i++)
            {
                if (poiPositions[i] != null)
                {
                    // Convertir posición mundial a local relativa al planeta
                    initialLocalPositions[i] = planetTransform.InverseTransformPoint(poiPositions[i].position);
                }
            }
            Debug.Log($"[POIManager] Guardadas {initialLocalPositions.Length} posiciones locales iniciales");
        }
    }

    void Update()
    {
        if (planetTransform == null || Camera.main == null) return;

        // ✅ ACTUALIZAR POSICIONES DE REFERENCIA con la rotación del planeta
        UpdatePOIPositionsWithPlanetRotation();

        float distance = Vector3.Distance(Camera.main.transform.position, planetTransform.position);
        
        if (distance < poiDistanceThreshold && !poisVisible)
        {
            ShowPOIs();
            poisVisible = true;
        }
        else if (distance >= poiDistanceThreshold && poisVisible)
        {
            HidePOIs();
            poisVisible = false;
        }
    }

    // ✅ ACTUALIZAR: Actualizar posiciones de POIs con la rotación actual del planeta
    private void UpdatePOIPositionsWithPlanetRotation()
    {
        if (poiPositions == null || initialLocalPositions == null || planetTransform == null) return;

        for (int i = 0; i < poiPositions.Length; i++)
        {
            if (poiPositions[i] != null && i < initialLocalPositions.Length)
            {
                // Convertir posición local inicial a posición mundial actual (considerando rotación del planeta)
                Vector3 worldPos = planetTransform.TransformPoint(initialLocalPositions[i]);
                poiPositions[i].position = worldPos;
            }
        }
    }

    [ContextMenu("SnapMarkersToSurface")]
    public void SnapMarkersToSurface()
    {
        if (planetTransform == null || poiPositions == null) return;
        
        // ✅ ACTUALIZAR posiciones primero
        UpdatePOIPositionsWithPlanetRotation();
        
        float radius = GetPlanetRadius();
        Debug.Log($"[POIManager] SnapMarkersToSurface - radius = {radius}");

        foreach (var pos in poiPositions)
        {
            if (pos == null) continue;
            pos.localScale = Vector3.one;

            Vector3 dir = (pos.position - planetTransform.position).normalized;
            pos.position = planetTransform.position + dir * radius;

            Debug.Log($"[POIManager] Marker '{pos.name}' snapped to {pos.position}");
        }

        // ✅ ACTUALIZAR posiciones locales después del snap
        if (initialLocalPositions == null || initialLocalPositions.Length != poiPositions.Length)
        {
            initialLocalPositions = new Vector3[poiPositions.Length];
        }

        for (int i = 0; i < poiPositions.Length; i++)
        {
            if (poiPositions[i] != null)
            {
                initialLocalPositions[i] = planetTransform.InverseTransformPoint(poiPositions[i].position);
            }
        }
    }

    public void ShowPOIs()
    {
        // ✅ ACTUALIZAR posiciones primero
        UpdatePOIPositionsWithPlanetRotation();

        // ✅ VERIFICAR si ya hay POIs antes de crear nuevos
        if (spawnedPOIs.Count > 0)
        {
            Debug.LogWarning("[POIManager] Ya hay POIs creados. Usando HidePOIs() primero.");
            return;
        }

        if (poiPositions == null || poiPositions.Length == 0 || mainPrefabs == null || mainPrefabs.Length == 0)
        {
            Debug.LogWarning("No hay posiciones o prefabs configurados!");
            return;
        }

        float radius = GetPlanetRadius();

        for (int i = 0; i < poiPositions.Length; i++)
        {
            var pos = poiPositions[i];
            if (pos == null) continue;

            Vector3 direction = (pos.position - planetTransform.position).normalized;
            Vector3 worldPos = planetTransform.position + direction * radius;

            GameObject prefabToUse = mainPrefabs[i % mainPrefabs.Length];

            var cube = Instantiate(prefabToUse, worldPos, Quaternion.identity, planetTransform);

            var poiCube = cube.GetComponent<POICubePrincipal>();
            if (poiCube != null)
            {
                poiCube.Initialize(pos, travelController, planetTransform, this);
                poiCube.heightAboveSurface = poiOffsetFromSurface; 
            }

            spawnedPOIs.Add(cube);
            Debug.Log($"[POIManager] Instanciado {prefabToUse.name} en {worldPos}");
        }
    }

    public void HidePOIs()
    {
        foreach (var poi in spawnedPOIs)
        {
            if (poi != null)
                Destroy(poi);
        }
        spawnedPOIs.Clear();

        foreach (var poi in spawnedSecondaryPOIs)
        {
            if (poi != null)
                Destroy(poi);
        }
        spawnedSecondaryPOIs.Clear();

        Debug.Log($"[POIManager] Todos los POIs destruidos. Principales: {spawnedPOIs.Count}, Secundarios: {spawnedSecondaryPOIs.Count}");
    }

    public void RegisterSecondaryPOI(GameObject secondaryPOI)
    {
        if (!spawnedSecondaryPOIs.Contains(secondaryPOI))
        {
            spawnedSecondaryPOIs.Add(secondaryPOI);
            Debug.Log($"[POIManager] POI secundario registrado. Total: {spawnedSecondaryPOIs.Count}");
        }
    }

    public void ClearSecondaryPOIs()
    {
        foreach (var poi in spawnedSecondaryPOIs)
        {
            if (poi != null)
                Destroy(poi);
        }
        spawnedSecondaryPOIs.Clear();
        Debug.Log($"[POIManager] POIs secundarios limpiados");
    }

    // ✅ NUEVO: Resetear posiciones de POIs a las iniciales
    public void ResetPOIPositions()
    {
        if (poiPositions == null || initialLocalPositions == null || planetTransform == null) return;

        for (int i = 0; i < poiPositions.Length; i++)
        {
            if (poiPositions[i] != null && i < initialLocalPositions.Length)
            {
                Vector3 worldPos = planetTransform.TransformPoint(initialLocalPositions[i]);
                poiPositions[i].position = worldPos;
            }
        }
        Debug.Log("[POIManager] Posiciones de POIs reseteadas");
    }

    private float GetPlanetRadius()
    {
        if (planetTransform == null) return 1f;

        SphereCollider sphere = planetTransform.GetComponent<SphereCollider>();
        if (sphere != null)
            return sphere.radius * planetTransform.lossyScale.x;

        Renderer rend = planetTransform.GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            Vector3 ext = rend.bounds.extents;
            return Mathf.Max(ext.x, Mathf.Max(ext.y, ext.z));
        }

        return Mathf.Max(planetTransform.lossyScale.x, planetTransform.lossyScale.y) * 0.5f;
    }

    void OnDrawGizmosSelected()
    {
        if (poiPositions != null)
        {
            Gizmos.color = Color.yellow;
            foreach (var pos in poiPositions)
            {
                if (pos != null)
                    Gizmos.DrawSphere(pos.position, 0.05f);
            }
        }

        if (planetTransform != null)
        {
            Gizmos.color = Color.cyan;
            float r = GetPlanetRadius();
            Gizmos.DrawWireSphere(planetTransform.position, r);
        }
    }
}