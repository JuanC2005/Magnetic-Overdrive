
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class MovimientoJoule : MonoBehaviour
{
    [Header("Parámetros de Movimiento")]
    public float velocidad = 8f;
    
    private Vector2 inputMovimiento;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true; 
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        inputMovimiento = context.ReadValue<Vector2>();
    }

    void FixedUpdate()
    {
        Vector3 movimiento = (transform.right * inputMovimiento.x + transform.forward * inputMovimiento.y).normalized;
        Vector3 nuevaPosicion = rb.position + movimiento * velocidad * Time.fixedDeltaTime;
        rb.MovePosition(nuevaPosicion);
    }
}