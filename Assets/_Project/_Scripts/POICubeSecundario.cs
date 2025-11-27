

using UnityEngine;

public class POICubeSecundario : MonoBehaviour
{
    [Header("Configuración de Viaje")]
    public string sceneToLoad = "Escena1";
    public string poiName = "";
    public Sprite sceneSprite; // ← CADA POI TIENE SU PROPIO SPRITE
    
    private void OnMouseDown()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTravelConfirmation(poiName, sceneToLoad, sceneSprite);
        }
        else
        {
            Debug.LogError("UIManager no encontrado!");
        }
    }
}