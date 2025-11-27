using UnityEngine;

public class SceneTravelManager : MonoBehaviour
{
    void Start()
    {
        // Verificar que EventManager existe
        if (EventManager.Instance == null)
        {
            Debug.LogError("EventManager no encontrado! Asegúrate de tenerlo en la escena.");
            return;
        }
        
        // Suscribirse a eventos
        EventManager.Instance.OnTravelRequest += LoadScene;
        EventManager.Instance.OnTravelCancel += OnTravelCanceled;
    }
    
    void OnDestroy()
    {
        // Importante: desuscribirse para evitar memory leaks
        if (EventManager.Instance != null)
        {
            EventManager.Instance.OnTravelRequest -= LoadScene;
            EventManager.Instance.OnTravelCancel -= OnTravelCanceled;
        }
    }
    
    void LoadScene(string sceneName)
    {
        Debug.Log($"Cargando escena: {sceneName}");
        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }
    
    void OnTravelCanceled()
    {
        Debug.Log("Viaje cancelado - el jugador se queda donde está");
    }
}