using UnityEngine;
using UnityEngine.InputSystem;

public class Snowball : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float growthRate = 0.15f;
    public float maxSize = 4f;
    public float currentSize = 1f;

    public Mains gameManager;

    private bool isHolding = false;

    void Update()
    {
        if (Mouse.current != null)
        {
            isHolding = Mouse.current.leftButton.isPressed;
        }

        if (isHolding)
        {
            Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
            Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(
                new Vector3(mouseScreenPos.x, mouseScreenPos.y, 0f)
            );
            mouseWorldPos.z = 0f;

            transform.position = Vector3.MoveTowards(
                transform.position,
                mouseWorldPos,
                moveSpeed * Time.deltaTime
            );

            currentSize = Mathf.Min(currentSize + growthRate * Time.deltaTime, maxSize);
            transform.localScale = Vector3.one * currentSize;
        }

        if (currentSize >= maxSize && gameManager != null)
        {
            gameManager.OnSnowballComplete();
        }
    }
}