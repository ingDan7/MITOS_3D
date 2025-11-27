using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimatorCharacter : MonoBehaviour
{
    [System.Serializable]
    public class MovementPoint
    {
        public Vector3 position;
        public Vector3 rotation;
    }

    [Header("CONFIGURACIÓN OBJETO")]
    public GameObject targetObject;

    [Header("PUNTOS DEL RECORRIDO")]
    public List<MovementPoint> puntosDeInteres = new List<MovementPoint>();

    [Header("AJUSTES MOVIMIENTO - SUAVIZADO")]
    [Range(0.5f, 10.0f)]
    public float duracionPorPunto = 3.0f;
    [Range(0.1f, 5.0f)]
    public float duracionRotacion = 2.0f;
    [Range(0.5f, 5.0f)]
    public float tiempoEsperaEnPuntos = 2.0f;
    
    [Header("CURVAS DE SUAVIZADO")]
    public AnimationCurve curvaMovimiento = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public AnimationCurve curvaRotacion = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("DEBUG")]
    [SerializeField] private bool enMovimiento = false;
    [SerializeField] private string estadoActual = "Esperando";

    private Vector3 posicionInicial;
    private Vector3 rotacionInicial;
    private Coroutine corrutinaRecorrido;

    void Start()
    {
        Debug.Log("🟢 AnimatorCharacter - Start() ejecutado");
        
        if (targetObject == null)
            targetObject = this.gameObject;

        if (curvaMovimiento.length == 0)
            curvaMovimiento = AnimationCurve.EaseInOut(0, 0, 1, 1);
        
        if (curvaRotacion.length == 0)
            curvaRotacion = AnimationCurve.EaseInOut(0, 0, 1, 1);

        GuardarEstadoInicial();
        Debug.Log("🔢 Número de puntos de interés: " + puntosDeInteres.Count);
    }

    public void IniciarRecorrido()
    {
        Debug.Log("🟡 IniciarRecorrido() llamado");

        if (enMovimiento)
        {
            Debug.Log("❌ Ya está en movimiento - Deteniendo y reiniciando...");
            DetenerRecorrido();
            StartCoroutine(ReiniciarRecorrido());
            return;
        }

        if (puntosDeInteres.Count == 0)
        {
            Debug.Log("❌ No hay puntos de interés configurados");
            return;
        }

        if (targetObject == null)
        {
            Debug.Log("❌ No hay objeto asignado");
            return;
        }

        Debug.Log("🎬 Iniciando recorrido...");
        corrutinaRecorrido = StartCoroutine(EjecutarRecorridoCompleto());
    }

    private IEnumerator ReiniciarRecorrido()
    {
        yield return new WaitForSeconds(0.1f);
        Debug.Log("🔄 Reiniciando recorrido...");
        corrutinaRecorrido = StartCoroutine(EjecutarRecorridoCompleto());
    }

    private IEnumerator EjecutarRecorridoCompleto()
    {
        enMovimiento = true;
        estadoActual = "Iniciando recorrido";
        Debug.Log("🚀 Corrutina iniciada - Recorriendo " + puntosDeInteres.Count + " puntos");

        for (int i = 0; i < puntosDeInteres.Count; i++)
        {
            if (puntosDeInteres[i] == null)
            {
                Debug.LogError($"❌ Punto {i} es NULL!");
                continue;
            }
            
            Debug.Log($"📍 Moviendo al punto {i}: {puntosDeInteres[i].position}");
            estadoActual = $"Moviendo al punto {i}";
            
            yield return StartCoroutine(MoverSuavementeHaciaPunto(puntosDeInteres[i]));
            
            Debug.Log($"⏳ Esperando en punto {i}");
            estadoActual = $"Esperando en punto {i}";
            yield return new WaitForSeconds(tiempoEsperaEnPuntos);
        }

        Debug.Log("🔙 Regresando a posición inicial: " + posicionInicial);
        estadoActual = "Regresando al inicio";
        
        MovementPoint puntoInicial = new MovementPoint();
        puntoInicial.position = posicionInicial;
        puntoInicial.rotation = rotacionInicial;
        
        yield return StartCoroutine(MoverSuavementeHaciaPunto(puntoInicial));

        enMovimiento = false;
        estadoActual = "Recorrido completado";
        Debug.Log("✅ Recorrido completado");
    }

    private IEnumerator MoverSuavementeHaciaPunto(MovementPoint puntoDestino)
    {
        if (puntoDestino == null)
        {
            Debug.LogError("❌ puntoDestino es NULL!");
            yield break;
        }

        Debug.Log($"🔄 Movimiento suave hacia: {puntoDestino.position}");
        
        float tiempoTranscurrido = 0f;
        Vector3 posicionInicio = targetObject.transform.position;
        Quaternion rotacionInicio = targetObject.transform.rotation;
        Quaternion rotacionDestino = Quaternion.Euler(puntoDestino.rotation);

        float duracionMovimiento = duracionPorPunto;

        while (tiempoTranscurrido < duracionMovimiento)
        {
            tiempoTranscurrido += Time.deltaTime;
            float porcentaje = tiempoTranscurrido / duracionMovimiento;
            
            float porcentajeSuavizadoMovimiento = curvaMovimiento.Evaluate(porcentaje);
            float porcentajeSuavizadoRotacion = curvaRotacion.Evaluate(porcentaje);
            
            targetObject.transform.position = Vector3.Lerp(
                posicionInicio, 
                puntoDestino.position, 
                porcentajeSuavizadoMovimiento
            );
            
            targetObject.transform.rotation = Quaternion.Slerp(
                rotacionInicio, 
                rotacionDestino, 
                porcentajeSuavizadoRotacion
            );

            yield return null;
        }

        targetObject.transform.position = puntoDestino.position;
        targetObject.transform.rotation = rotacionDestino;
        
        Debug.Log("✓ Movimiento suave completado");
    }

    public void GuardarEstadoInicial()
    {
        if (targetObject != null)
        {
            posicionInicial = targetObject.transform.position;
            rotacionInicial = targetObject.transform.eulerAngles;
            Debug.Log("📍 Posición inicial guardada: " + posicionInicial);
        }
    }

    public void AgregarPuntoActual()
    {
        if (targetObject != null)
        {
            MovementPoint nuevoPunto = new MovementPoint();
            nuevoPunto.position = targetObject.transform.position;
            nuevoPunto.rotation = targetObject.transform.eulerAngles;
            puntosDeInteres.Add(nuevoPunto);
            Debug.Log("➕ Punto agregado: " + nuevoPunto.position + " (Total: " + puntosDeInteres.Count + ")");
        }
    }

    public void LimpiarTodosLosPuntos()
    {
        puntosDeInteres.Clear();
        Debug.Log("🗑️ Todos los puntos eliminados");
    }

    public void DetenerRecorrido()
    {
        if (corrutinaRecorrido != null)
        {
            StopCoroutine(corrutinaRecorrido);
        }
        enMovimiento = false;
        estadoActual = "Detenido manualmente";
        Debug.Log("⏹️ Recorrido detenido manualmente");
    }

    [ContextMenu("Probar Recorrido Desde Inspector")]
    public void ProbarRecorridoDesdeInspector()
    {
        Debug.Log("🔧 Probando recorrido desde inspector...");
        IniciarRecorrido();
    }
}