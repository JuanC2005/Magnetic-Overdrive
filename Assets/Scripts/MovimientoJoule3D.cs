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
    private GameplayInputRouter input;
    private JouleCameraFollow cameraRig;
    private JouleMagneticController magneticController;
    private Vector2 inputMovimiento;
    private bool enSuelo;
    private float tiempoBloqueoSuelo;

    public bool EstaEnSuelo => enSuelo;
    public Vector3 Velocidad => rb != null ? rb.linearVelocity : Vector3.zero;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        animator = GetComponentInChildren<Animator>();
        input = GetComponent<GameplayInputRouter>();
        cameraRig = FindFirstObjectByType<JouleCameraFollow>();
        magneticController = GetComponent<JouleMagneticController>();
    }

    private void OnEnable()
    {
        if (input != null)
        {
            input.MoveChanged += OnMoveChanged;
            input.JumpPerformed += OnJumpPerformed;
        }
    }

    private void OnDisable()
    {
        if (input != null)
        {
            input.MoveChanged -= OnMoveChanged;
            input.JumpPerformed -= OnJumpPerformed;
        }
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        OnMoveChanged(context.ReadValue<Vector2>());
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.performed && enSuelo)
        {
            Saltar();
        }
    }

    private void OnMoveChanged(Vector2 value) => inputMovimiento = value;

    private void OnJumpPerformed() => Saltar();

    private void Saltar()
    {
        if (magneticController != null && magneticController.IsAttached)
        {
            magneticController.ReleaseMagnet(true);
            return;
        }

        if (!enSuelo)
        {
            return;
        }

        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(Vector3.up * fuerzaSalto, ForceMode.Impulse);
        enSuelo = false;
        tiempoBloqueoSuelo = 0.15f;

        if (animator != null)
        {
            animator.SetBool("EnSuelo", false);
            animator.SetTrigger("Saltar");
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

        Vector3 forward = cameraRig != null ? cameraRig.PlanarForward : Vector3.forward;
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        Vector3 direccion = (right * inputMovimiento.x + forward * inputMovimiento.y).normalized;

        if (magneticController != null && magneticController.IsAttached)
        {
            if (animator != null)
            {
                animator.SetBool("EnSuelo", false);
            }

            return;
        }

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

            if (TieneParametro("VelocidadVertical", AnimatorControllerParameterType.Float))
            {
                animator.SetFloat("VelocidadVertical", rb.linearVelocity.y);
            }
        }
    }

    private bool TieneParametro(string nombre, AnimatorControllerParameterType tipo)
    {
        foreach (AnimatorControllerParameter parametro in animator.parameters)
        {
            if (parametro.name == nombre && parametro.type == tipo)
            {
                return true;
            }
        }

        return false;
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
