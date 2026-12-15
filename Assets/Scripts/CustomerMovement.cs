using System;
using UnityEngine;

public class CustomerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float stoppingDistance = 0.03f;

    private Vector3 targetPosition;
    private bool isMoving;

    private Action onArrived;

    public bool IsMoving => isMoving;

    private void Update()
    {
        if (!isMoving)
            return;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * Time.deltaTime
        );

        if (Vector3.Distance(
            transform.position,
            targetPosition
        ) <= stoppingDistance)
        {
            transform.position = targetPosition;

            isMoving = false;

            Action callback = onArrived;
            onArrived = null;

            callback?.Invoke();
        }
    }

    public void MoveTo(
        Vector3 destination,
        Action arrivedCallback = null
    )
    {
        targetPosition = destination;
        onArrived = arrivedCallback;
        isMoving = true;
    }

    public void StopMovement()
    {
        isMoving = false;
        onArrived = null;
    }

    
    public void SetMoveSpeed(float speed)
    {
        moveSpeed = Mathf.Max(0.1f, speed);
    }
}
