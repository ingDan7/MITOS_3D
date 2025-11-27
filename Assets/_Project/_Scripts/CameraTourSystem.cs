using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraTourSystem : MonoBehaviour
{
    [System.Serializable]
    public class CameraPoint
    {
        public Vector3 position;
        public Vector3 rotation;
    }

    [Header("CONFIGURACIÓN CÁMARA")]
    public Camera miCamara;

    [Header("PUNTOS DEL RECORRIDO")]
    public List<CameraPoint> puntosDeInteres = new List<CameraPoint>();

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
        Debug.Log("🟢 CameraTourSystem - Start() ejecutado");
        
        if (miCamara == null)
            miCamara = Camera.main;

        // Configurar curvas suaves por defecto
        if (curvaMovimiento.length == 0)
        {
            curvaMovimiento = AnimationCurve.EaseInOut(0, 0, 1, 1);
        }
        if (curvaRotacion.length == 0)
        {
            curvaRotacion = AnimationCurve.EaseInOut(0, 0, 1, 1);
        }

        GuardarEstadoInicial();
        Debug.Log("🔢 Número de puntos de interés: " + puntosDeInteres.Count);
    }

    public void IniciarRecorridoCamara()
    {
        Debug.Log("🟡 Botón presionado - IniciarRecorridoCamara() llamado");
        Debug.Log("📊 Estado: enMovimiento=" + enMovimiento + ", puntosCount=" + puntosDeInteres.Count);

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

        if (miCamara == null)
        {
            Debug.Log("❌ No hay cámara asignada");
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

        // Recorrer todos los puntos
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
        
        CameraPoint puntoInicial = new CameraPoint();
        puntoInicial.position = posicionInicial;
        puntoInicial.rotation = rotacionInicial;
        
        yield return StartCoroutine(MoverSuavementeHaciaPunto(puntoInicial));

        enMovimiento = false;
        estadoActual = "Recorrido completado";
        Debug.Log("✅ Recorrido completado");
    }

    private IEnumerator MoverSuavementeHaciaPunto(CameraPoint puntoDestino)
    {
        if (puntoDestino == null)
        {
            Debug.LogError("❌ puntoDestino es NULL!");
            yield break;
        }

        Debug.Log($"🔄 Movimiento suave hacia: {puntoDestino.position}");
        
        float tiempoTranscurrido = 0f;
        Vector3 posicionInicio = miCamara.transform.position;
        Quaternion rotacionInicio = miCamara.transform.rotation;
        Quaternion rotacionDestino = Quaternion.Euler(puntoDestino.rotation);

        // CALCULO SIMPLIFICADO - Usar duración fija sin multiplicar por distancia
        float duracionMovimiento = duracionPorPunto;

        Debug.Log($"🎯 Duración fija: {duracionMovimiento:F2}s");

        while (tiempoTranscurrido < duracionMovimiento)
        {
            tiempoTranscurrido += Time.deltaTime;
            float porcentaje = tiempoTranscurrido / duracionMovimiento;
            
            // Aplicar curva de suavizado al movimiento
            float porcentajeSuavizadoMovimiento = curvaMovimiento.Evaluate(porcentaje);
            float porcentajeSuavizadoRotacion = curvaRotacion.Evaluate(porcentaje);
            
            // Movimiento SUAVE con curva
            miCamara.transform.position = Vector3.Lerp(
                posicionInicio, 
                puntoDestino.position, 
                porcentajeSuavizadoMovimiento
            );
            
            // Rotación SUAVE con curva
            miCamara.transform.rotation = Quaternion.Slerp(
                rotacionInicio, 
                rotacionDestino, 
                porcentajeSuavizadoRotacion
            );

            yield return null;
        }

        // Asegurar posición exacta al final
        miCamara.transform.position = puntoDestino.position;
        miCamara.transform.rotation = rotacionDestino;
        
        Debug.Log("✓ Movimiento suave completado");
    }

    public void GuardarEstadoInicial()
    {
        if (miCamara != null)
        {
            posicionInicial = miCamara.transform.position;
            rotacionInicial = miCamara.transform.eulerAngles;
            Debug.Log("📍 Posición inicial guardada: " + posicionInicial);
        }
    }

    public void AgregarPuntoActual()
    {
        if (miCamara != null)
        {
            CameraPoint nuevoPunto = new CameraPoint();
            nuevoPunto.position = miCamara.transform.position;
            nuevoPunto.rotation = miCamara.transform.eulerAngles;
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
        IniciarRecorridoCamara();
    }

    [ContextMenu("Configurar Movimiento Rápido")]
    public void ConfigurarMovimientoRapido()
    {
        duracionPorPunto = 1.5f;
        duracionRotacion = 1.0f;
        tiempoEsperaEnPuntos = 1.0f;
        Debug.Log("⚡ Configurado movimiento rápido");
    }

    [ContextMenu("Configurar Movimiento Normal")]
    public void ConfigurarMovimientoNormal()
    {
        duracionPorPunto = 2.5f;
        duracionRotacion = 1.5f;
        tiempoEsperaEnPuntos = 1.5f;
        Debug.Log("🔵 Configurado movimiento normal");
    }

    [ContextMenu("Configurar Movimiento Lento y Suave")]
    public void ConfigurarMovimientoLento()
    {
        duracionPorPunto = 4.0f;
        duracionRotacion = 2.0f;
        tiempoEsperaEnPuntos = 2.0f;
        
        // Curva más suave
        curvaMovimiento = new AnimationCurve(
            new Keyframe(0, 0, 0, 0),
            new Keyframe(0.3f, 0.2f, 1, 1),
            new Keyframe(0.7f, 0.8f, 1, 1),
            new Keyframe(1, 1, 0, 0)
        );
        
        Debug.Log("🐌 Configurado movimiento lento y suave");
    }
}