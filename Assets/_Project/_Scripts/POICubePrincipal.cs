using UnityEngine;

public class POICubePrincipal : MonoBehaviour
{
    private Transform poiReference;
    private CameraTravelAndZoom travelController;
    private Transform planetTransform;
    private POIManager poiManager; // ✅ NUEVO: Referencia al POIManager
    private bool initialized = false;

    [Header("Grupo de POIs secundarios")]
    public GameObject[] secondaryPOIPrefabs;
    public string secondaryReferenceTag = "SecondaryPOI";
    public float secondaryPOIOffset = 0.02f;

    [Header("Configuración POI")]
    [Tooltip("Offset relativo al radio del planeta (ej: 0.01 = 1%)")]
    public float heightAboveSurface = 0.01f;

    private bool subscribed = false;

    // ✅ MODIFICADO: Ahora recibe POIManager
    public void Initialize(Transform reference, CameraTravelAndZoom controller, Transform planet, POIManager manager)
    {
        poiReference = reference;
        travelController = controller;
        planetTransform = planet;
        poiManager = manager; // ✅ Guardar referencia
        initialized = true;
        UpdatePosition();
    }

    private void Update()
    {
        if (initialized && planetTransform != null && poiReference != null)
            UpdatePosition();
    }

    private void UpdatePosition()
    {
        float radius = GetPlanetRadius();
        Vector3 dir = (poiReference.position - planetTransform.position).normalized;
        float offset = radius * heightAboveSurface;
        transform.position = planetTransform.position + dir * (radius + offset);
        transform.LookAt(transform.position + dir);
    }

    private float GetPlanetRadius()
    {
        if (planetTransform == null) return 1f;

        SphereCollider sphere = planetTransform.GetComponent<SphereCollider>();
        if (sphere != null)
            return sphere.radius * planetTransform.lossyScale.x;

        Renderer rend = planetTransform.GetComponentInChildren<Renderer>();
        if (rend != null)
            return Mathf.Max(rend.bounds.extents.x, Mathf.Max(rend.bounds.extents.y, rend.bounds.extents.z));

        return Mathf.Max(planetTransform.lossyScale.x, planetTransform.lossyScale.y) * 0.5f;
    }

    private void SnapReferenceToSurface(Transform reference)
    {
        if (planetTransform == null || reference == null) return;
        
        float radius = GetPlanetRadius();
        Vector3 dir = (reference.position - planetTransform.position).normalized;
        reference.position = planetTransform.position + dir * radius;
        
        Debug.Log($"[POICube] Referencia '{reference.name}' snapada a superficie: {reference.position}");
    }

    protected virtual void OnMouseDown()
    {
        if (!initialized || travelController == null) return;

        if (!subscribed)
        {
            travelController.OnTravelCompleted += OnCameraTravelCompleted;
            subscribed = true;
        }

        float planetRadius = GetPlanetRadius();
        float absoluteHeight = Mathf.Max(0.05f, heightAboveSurface * planetRadius);

        if (Mathf.Abs(heightAboveSurface) < 0.5f)
        {
            absoluteHeight = Mathf.Abs(heightAboveSurface) * planetRadius;
        }
        else
        {
            absoluteHeight = Mathf.Abs(heightAboveSurface);
        }

        travelController.StartTravelTo(
            transform.position,
            overrideHeightAboveSurface: absoluteHeight,
            overrideDuration: 1f,
            overrideTilt: 10f
        );

        gameObject.SetActive(false);
        Debug.Log($"[POICube] Iniciando viaje hacia {transform.position} con altura absoluta {absoluteHeight}");
    }

    private void OnCameraTravelCompleted()
    {
        SpawnSecondaryPOIs();
        travelController.OnTravelCompleted -= OnCameraTravelCompleted;
        subscribed = false;
        Destroy(gameObject, 0.1f);
    }

    private void SpawnSecondaryPOIs()
    {
        if (secondaryPOIPrefabs == null || secondaryPOIPrefabs.Length == 0) 
        {
            Debug.LogWarning($"[POICube] No hay POIs secundarios configurados");
            return;
        }

        GameObject[] refObjects = GameObject.FindGameObjectsWithTag(secondaryReferenceTag);
        Debug.Log($"[POICube] Encontradas {refObjects.Length} referencias con tag '{secondaryReferenceTag}'");
        
        foreach (GameObject refObj in refObjects)
        {
            SnapReferenceToSurface(refObj.transform);
        }
        
        if (refObjects.Length >= secondaryPOIPrefabs.Length)
        {
            for (int i = 0; i < secondaryPOIPrefabs.Length; i++)
            {
                SpawnSingleSecondaryPOI(secondaryPOIPrefabs[i], refObjects[i].transform, i);
            }
        }
        else
        {
            Debug.LogError($"[POICube] No hay suficientes referencias. Necesitas: {secondaryPOIPrefabs.Length}, Tienes: {refObjects.Length}");
        }
    }

    private void SpawnSingleSecondaryPOI(GameObject prefab, Transform reference, int index)
    {
        float radius = GetPlanetRadius();
        Vector3 dir = (reference.position - planetTransform.position).normalized;
        float offset = radius * secondaryPOIOffset;
        Vector3 correctPosition = planetTransform.position + dir * (radius + offset);
        
        var newPOI = Instantiate(prefab, correctPosition, Quaternion.identity, planetTransform);
        newPOI.transform.LookAt(newPOI.transform.position + dir);
        
        var cube = newPOI.GetComponent<POICubePrincipal>();
        if (cube != null)
        {
            cube.Initialize(reference, travelController, planetTransform, poiManager);
            cube.heightAboveSurface = secondaryPOIOffset;
        }

        // ✅ REGISTRAR el POI secundario en el POIManager
        if (poiManager != null)
        {
            poiManager.RegisterSecondaryPOI(newPOI);
        }
        
        Debug.Log($"[POICube] POI secundario {index} creado y registrado");
    }

    private void OnDrawGizmos()
    {
        if (initialized && planetTransform != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(planetTransform.position, transform.position);
        }
    }

    public void ResetPOI()
    {
        gameObject.SetActive(true);
        
        if (initialized && poiReference != null && planetTransform != null)
        {
            UpdatePosition();
        }
    }
}