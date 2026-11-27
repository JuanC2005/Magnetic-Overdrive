using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class MovimientoJoule3D : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidad = 7f;
    public float velocidadRotacion = 10f;

    [Header("Salto")]
    public float fuerzaSalto = 6f;
    public Transform detectorSuelo;
    public float radioSuelo = 0.25f;
    public LayerMask capaSuelo;

    private Rigidbody rb;
    private Animator animator;
    private Vector2 inputMovimiento;
    private bool enSuelo;
    private float tiempoBloqueoSuelo;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        animator = GetComponentInChildren<Animator>();
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        inputMovimiento = context.ReadValue<Vector2>();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.performed && enSuelo)
        {
            // Limpia velocidad vertical previa para que el salto siempre tenga la misma altura
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            rb.AddForce(Vector3.up * fuerzaSalto, ForceMode.Impulse);

            // Evita detectar el suelo en los primeros frames del despegue
            enSuelo = false;
            tiempoBloqueoSuelo = 0.15f;

            if (animator != null)
            {
                animator.SetBool("EnSuelo", false);
                animator.SetTrigger("Saltar");
            }
        }
    }

    void FixedUpdate()
    {
        if (tiempoBloqueoSuelo > 0f)
        {
            tiempoBloqueoSuelo -= Time.fixedDeltaTime;
            enSuelo = false;
        }
        else
        {
            // Solo vuelve a detectar el suelo cuando Joule ya empezó a caer
            enSuelo = rb.linearVelocity.y <= 0.1f && DetectarSuelo();
        }

        Vector3 direccion = new Vector3(inputMovimiento.x, 0f, inputMovimiento.y).normalized;

        if (direccion.magnitude >= 0.1f)
        {
            Vector3 velocidadObjetivo = direccion * velocidad;
            rb.linearVelocity = new Vector3(velocidadObjetivo.x, rb.linearVelocity.y, velocidadObjetivo.z);

            Quaternion rotacionObjetivo = Quaternion.LookRotation(direccion);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, velocidadRotacion * Time.fixedDeltaTime);
        }
        else
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }

        if (animator != null)
        {
            animator.SetBool("EnSuelo", enSuelo);
            animator.SetFloat("Velocidad", direccion.magnitude, 0.1f, Time.fixedDeltaTime);
        }
    }

    private bool DetectarSuelo()
    {
        Vector3 puntoChequeo = detectorSuelo != null ? detectorSuelo.position : transform.position;
        Collider[] colisiones = Physics.OverlapSphere(puntoChequeo, radioSuelo, capaSuelo, QueryTriggerInteraction.Ignore);

        foreach (Collider col in colisiones)
        {
            if (!col.transform.IsChildOf(transform))
            {
                return true;
            }
        }

        return false;
    }
}