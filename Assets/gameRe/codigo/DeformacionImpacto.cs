using UnityEngine;

public class DeformacionImpacto : MonoBehaviour
{
    [SerializeField, Min(1f)] private float velocidadRetorno = 16f;
    private Vector3 escalaBase;

    void Awake() => escalaBase = transform.localScale;

    void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, escalaBase, velocidadRetorno * Time.deltaTime);
    }

    public void Deformar(float escalaX, float escalaY)
    {
        transform.localScale = new Vector3(escalaBase.x * escalaX, escalaBase.y * escalaY, escalaBase.z);
    }
}
