using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BirdsMove : MonoBehaviour
{
    [System.Serializable]
    public class MovementPoint
    {
        public Vector3 position;
        public Vector3 rotation;
    }

    [Header("PUNTOS DEL RECORRIDO")]
    public List<MovementPoint> puntosDeInteres = new List<MovementPoint>();

    [Header("VELOCIDAD MOVIMIENTO")]
    [Range(0.1f, 10.0f)]
    public float velocidadMovimiento = 2.0f;

    [Header("SUAVIZADO")]
    public AnimationCurve curvaMovimiento = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public AnimationCurve curvaRotacion = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("LOOP")]
    public bool loopInfinito = true;

    void Start()
    {
        Debug.Log("🟢 BirdsMove - Iniciando movimiento automático");
        
        // Configurar curvas por defecto si están vacías
        if (curvaMovimiento.length == 0)
            curvaMovimiento = AnimationCurve.EaseInOut(0, 0, 1, 1);
        
        if (curvaRotacion.length == 0)
            curvaRotacion = AnimationCurve.EaseInOut(0, 0, 1, 1);

        // Iniciar movimiento automáticamente si hay puntos
        if (puntosDeInteres.Count > 0)
        {
            StartCoroutine(EjecutarRecorridoCompleto());
        }
        else
        {
            Debug.LogWarning("⚠️ No hay puntos de interés configurados");
        }
    }

    private IEnumerator EjecutarRecorridoCompleto()
    {
        Debug.Log("🚀 Iniciando recorrido automático con " + puntosDeInteres.Count + " puntos");
        Debug.Log("🎯 Velocidad: " + velocidadMovimiento);
        
        // Loop infinito
        while (loopInfinito)
        {
            // Recorrer todos los puntos
            for (int i = 0; i < puntosDeInteres.Count; i++)
            {
                if (puntosDeInteres[i] == null) continue;
                
                Debug.Log($"📍 Moviendo al punto {i}: {puntosDeInteres[i].position}");
                yield return StartCoroutine(MoverSuavementeHaciaPunto(puntosDeInteres[i]));
            }
            
            Debug.Log("🔁 Reiniciando loop...");
        }
    }

    private IEnumerator MoverSuavementeHaciaPunto(MovementPoint puntoDestino)
    {
        float tiempoTranscurrido = 0f;
        Vector3 posicionInicio = transform.position;
        Quaternion rotacionInicio = transform.rotation;
        Quaternion rotacionDestino = Quaternion.Euler(puntoDestino.rotation);

        // Calcular distancia y usar velocidad directamente
        float distancia = Vector3.Distance(posicionInicio, puntoDestino.position);
        float duracionMovimiento = distancia / velocidadMovimiento;

        // Mínimo de 1 segundo y máximo de 30 segundos por movimiento
        duracionMovimiento = Mathf.Clamp(duracionMovimiento, 1.0f, 30.0f);

        Debug.Log($"📏 Distancia: {distancia:F2} | ⏱️ Duración: {duracionMovimiento:F2}s");

        while (tiempoTranscurrido < duracionMovimiento)
        {
            tiempoTranscurrido += Time.deltaTime;
            float porcentaje = Mathf.Clamp01(tiempoTranscurrido / duracionMovimiento);
            
            float porcentajeSuavizadoMovimiento = curvaMovimiento.Evaluate(porcentaje);
            float porcentajeSuavizadoRotacion = curvaRotacion.Evaluate(porcentaje);
            
            // Movimiento
            transform.position = Vector3.Lerp(
                posicionInicio, 
                puntoDestino.position, 
                porcentajeSuavizadoMovimiento
            );
            
            // Rotación
            transform.rotation = Quaternion.Slerp(
                rotacionInicio, 
                rotacionDestino, 
                porcentajeSuavizadoRotacion
            );

            yield return null;
        }

        // Asegurar posición y rotación exactas al final
        transform.position = puntoDestino.position;
        transform.rotation = rotacionDestino;
        
        Debug.Log("✅ Llegó al punto destino");
    }

    [ContextMenu("Agregar Punto Actual")]
    public void AgregarPuntoActual()
    {
        MovementPoint nuevoPunto = new MovementPoint();
        nuevoPunto.position = transform.position;
        nuevoPunto.rotation = transform.eulerAngles;
        puntosDeInteres.Add(nuevoPunto);
        Debug.Log("➕ Punto agregado: " + nuevoPunto.position + " (Total: " + puntosDeInteres.Count + ")");
    }

    [ContextMenu("Limpiar Puntos")]
    public void LimpiarTodosLosPuntos()
    {
        puntosDeInteres.Clear();
        Debug.Log("🗑️ Todos los puntos eliminados");
    }

    [ContextMenu("Activar/Desactivar Loop")]
    public void ToggleLoop()
    {
        loopInfinito = !loopInfinito;
        Debug.Log("🔁 Loop infinito: " + (loopInfinito ? "ACTIVADO" : "DESACTIVADO"));
    }

    [ContextMenu("Velocidad Muy Lenta (Aves)")]
    public void ConfigurarVelocidadAves()
    {
        velocidadMovimiento = 0.5f;
        Debug.Log("🐦 Velocidad para aves configurada: " + velocidadMovimiento);
    }

    [ContextMenu("Velocidad Lenta")]
    public void ConfigurarVelocidadLenta()
    {
        velocidadMovimiento = 1.0f;
        Debug.Log("🐌 Velocidad lenta configurada: " + velocidadMovimiento);
    }

    [ContextMenu("Velocidad Normal")]
    public void ConfigurarVelocidadNormal()
    {
        velocidadMovimiento = 2.0f;
        Debug.Log("🚶 Velocidad normal configurada: " + velocidadMovimiento);
    }

    [ContextMenu("Velocidad Rápida")]
    public void ConfigurarVelocidadRapida()
    {
        velocidadMovimiento = 5.0f;
        Debug.Log("⚡ Velocidad rápida configurada: " + velocidadMovimiento);
    }

    [ContextMenu("DEBUG: Ver distancia actual")]
    public void DebugDistancia()
    {
        if (puntosDeInteres.Count > 1)
        {
            float distancia = Vector3.Distance(puntosDeInteres[0].position, puntosDeInteres[1].position);
            Debug.Log($"📏 Distancia entre punto 0 y 1: {distancia:F2} unidades");
        }
    }
}