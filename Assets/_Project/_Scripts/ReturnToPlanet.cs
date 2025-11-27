using UnityEngine;
using UnityEngine.SceneManagement;

public class ReturnToPlanet : MonoBehaviour
{
    [Header("Configuración Móvil")]
    public float swipeThreshold = 100f; // Distancia mínima del deslizamiento
    public bool enableSwipe = true;
    
    [Header("UI Mobile - Opcional")]
    public GameObject backButtonMobile; // Botón UI para volver
    
    private Vector2 fingerDownPosition;
    private Vector2 fingerUpPosition;
    
    void Start()
    {
        // Si estamos en móvil, mostrar botón de volver
        #if UNITY_ANDROID || UNITY_IOS
        if (backButtonMobile != null)
            backButtonMobile.SetActive(true);
        #endif
    }
    
    void Update()
    {
        // ✅ TECLADO (ESC) - para testing en Editor
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ReturnToMainScene();
        }
        
        // ✅ GESTOS TÁCTILES - solo en móvil
        if (enableSwipe && IsMobilePlatform())
        {
            HandleTouchInput();
        }
    }
    
    void HandleTouchInput()
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            
            switch (touch.phase)
            {
                case TouchPhase.Began:
                    fingerDownPosition = touch.position;
                    fingerUpPosition = touch.position;
                    break;
                    
                case TouchPhase.Ended:
                    fingerUpPosition = touch.position;
                    CheckSwipe();
                    break;
            }
        }
    }
    
    void CheckSwipe()
    {
        // Verificar desplazamiento suficiente
        float deltaX = fingerUpPosition.x - fingerDownPosition.x;
        float deltaY = fingerUpPosition.y - fingerDownPosition.y;
        
        // Priorizar deslizamiento horizontal (más común para "atrás")
        if (Mathf.Abs(deltaX) > swipeThreshold && Mathf.Abs(deltaX) > Mathf.Abs(deltaY))
        {
            // Deslizamiento de derecha a izquierda (como gesto "atrás")
            if (deltaX < 0)
            {
                ReturnToMainScene();
            }
        }
        // También considerar deslizamiento desde borde izquierdo
        else if (fingerDownPosition.x < Screen.width * 0.1f) // Si empezó en borde izquierdo
        {
            ReturnToMainScene();
        }
    }
    
    // ✅ MÉTODO PÚBLICO para botón UI
    public void OnBackButtonPressed()
    {
        ReturnToMainScene();
    }
    
    void ReturnToMainScene()
    {
        Debug.Log("Volviendo al planeta principal...");
        SceneManager.LoadScene("Planet"); // ← tu escena principal
    }
    
    bool IsMobilePlatform()
    {
        #if UNITY_ANDROID || UNITY_IOS
            return true;
        #else
            return false;
        #endif
    }
}