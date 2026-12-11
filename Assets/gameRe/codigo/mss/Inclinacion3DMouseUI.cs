using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(RectTransform))]
public class Inclinacion3DMouseUI : MonoBehaviour
{
    [Header("Ángulos Máximos de Rotación")]
    [SerializeField, Range(0f, 30f)] private float maxRotacionX = 8f;
    [SerializeField, Range(0f, 30f)] private float maxRotacionY = 10f;
    [SerializeField] private bool invertirEjes = false;

    [Header("Parallax Opcional")]
    [SerializeField] private float desplazamientoParallax = 12f;

    [Header("Suavizado")]
    [SerializeField, Min(0.1f)] private float suavizado = 8f;

    private RectTransform rectTransform;
    private Quaternion rotacionInicial;
    private Vector2 posicionInicial;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        rotacionInicial = rectTransform.localRotation;
        posicionInicial = rectTransform.anchoredPosition;
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 posMouse = mouse.position.ReadValue();
        float normX = Mathf.Clamp((posMouse.x / Mathf.Max(1f, Screen.width)) * 2f - 1f, -1f, 1f);
        float normY = Mathf.Clamp((posMouse.y / Mathf.Max(1f, Screen.height)) * 2f - 1f, -1f, 1f);

        float signo = invertirEjes ? -1f : 1f;
        float rotX = normY * maxRotacionX * signo;
        float rotY = -normX * maxRotacionY * signo;

        Quaternion objetivoRot = rotacionInicial * Quaternion.Euler(rotX, rotY, 0f);
        rectTransform.localRotation = Quaternion.Slerp(rectTransform.localRotation, objetivoRot, Time.unscaledDeltaTime * suavizado);

        if (desplazamientoParallax > 0f)
        {
            Vector2 objetivoPos = posicionInicial + new Vector2(normX, normY) * desplazamientoParallax * signo;
            rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, objetivoPos, Time.unscaledDeltaTime * suavizado);
        }
    }
}
