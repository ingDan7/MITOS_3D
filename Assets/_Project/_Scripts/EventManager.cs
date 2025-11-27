using UnityEngine;

public class EventManager : MonoBehaviour
{
    public static EventManager Instance;
    
    // Eventos para el sistema de viaje
    public System.Action<string> OnTravelRequest;  // Cuando se confirma viaje
    public System.Action OnTravelCancel;           // Cuando se cancela viaje
    
    void Awake()
    {
        // Singleton pattern - solo una instancia
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Persiste entre escenas
        }
        else
        {
            Destroy(gameObject);
        }
    }
}