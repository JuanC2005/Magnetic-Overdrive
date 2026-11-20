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
    public Transform detectorSuelo; // Opcional: si no se asigna, usa los pies del objeto
    public float radioSuelo = 0.25f;
    public LayerMask capaSuelo;

    private Rigidbody rb;
    private Vector2 inputMovimiento;
    private bool enSuelo;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
    }

    // Conectar al evento "Move" en Player Input
    public void OnMove(InputAction.CallbackContext context)
    {
        inputMovimiento = context.ReadValue<Vector2>();
    }

    // Conectar al evento "Jump" en Player Input
    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.performed && enSuelo)
        {
            rb.AddForce(Vector3.up * fuerzaSalto, ForceMode.Impulse);
        }
    }

    void FixedUpdate()
    {
        // Verificar si está tocando el suelo
        Vector3 puntoChequeo = detectorSuelo != null ? detectorSuelo.position : transform.position;
        enSuelo = Physics.CheckSphere(puntoChequeo, radioSuelo, capaSuelo);

        // Calcular dirección de movimiento en el plano XZ
        Vector3 direccion = new Vector3(inputMovimiento.x, 0f, inputMovimiento.y).normalized;

        if (direccion.magnitude >= 0.1f)
        {
            // Mover manteniendo la velocidad vertical actual (gravedad/salto)
            Vector3 velocidadObjetivo = direccion * velocidad;
            rb.linearVelocity = new Vector3(velocidadObjetivo.x, rb.linearVelocity.y, velocidadObjetivo.z);

            // Rotar suavemente hacia la dirección en la que se mueve
            Quaternion rotacionObjetivo = Quaternion.LookRotation(direccion);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, velocidadRotacion * Time.fixedDeltaTime);
        }
        else
        {
            // Frenar el deslizamiento horizontal cuando se sueltan las teclas
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
    }
}