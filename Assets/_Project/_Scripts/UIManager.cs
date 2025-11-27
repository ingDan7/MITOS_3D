using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;
    
    [Header("UI References")]
    public Canvas travelConfirmationCanvas;
    public TMP_Text confirmationText;
    public Image sceneImage; // ← Agrega esta referencia
    
    private string currentSceneToLoad;
    
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        
        travelConfirmationCanvas.gameObject.SetActive(false);
    }
    
    // MÉTODO MODIFICADO - ahora recibe sprite
    public void ShowTravelConfirmation(string poiName, string sceneToLoad, Sprite sceneSprite = null)
    {
        currentSceneToLoad = sceneToLoad;
        confirmationText.text = $"¿Deseas viajar a {poiName}?";
        
        // Configurar la imagen si se proporciona
        if (sceneImage != null)
        {
            if (sceneSprite != null)
            {
                sceneImage.sprite = sceneSprite;
                sceneImage.gameObject.SetActive(true);
            }
            else
            {
                sceneImage.gameObject.SetActive(false);
            }
        }
        
        travelConfirmationCanvas.gameObject.SetActive(true);
    }
    
    public void OnConfirmTravel()
    {
        travelConfirmationCanvas.gameObject.SetActive(false);
        
        if (EventManager.Instance != null)
        {
            EventManager.Instance.OnTravelRequest?.Invoke(currentSceneToLoad);
        }
        else
        {
            Debug.LogError("EventManager no encontrado!");
        }
    }
    
    public void OnCancelTravel()
    {
        travelConfirmationCanvas.gameObject.SetActive(false);
        
        if (EventManager.Instance != null)
        {
            EventManager.Instance.OnTravelCancel?.Invoke();
        }
    }
}