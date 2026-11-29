using UnityEngine;

public class DeformacionImpacto : MonoBehaviour
{
    [Header("Fuerza del Squash & Stretch al Recibir Golpe")]
    [SerializeField, Range(0.05f, 0.8f)] private float intensidadDeformacion = 0.32f;
    [SerializeField, Min(1f)] private float velocidadRetorno = 14f;

    private Vector3 escalaBase;

    void Awake()
    {
        escalaBase = transform.localScale;
    }

    void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, escalaBase, velocidadRetorno * Time.deltaTime);
    }

    public void DeformarPorGolpe()
    {
        float escalaX = 1f + intensidadDeformacion;
        float escalaY = Mathf.Max(0.2f, 1f - intensidadDeformacion * 0.85f);
        transform.localScale = new Vector3(escalaBase.x * escalaX, escalaBase.y * escalaY, escalaBase.z);
    }
}
