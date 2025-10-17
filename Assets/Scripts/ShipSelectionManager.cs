using UnityEngine;

public class ShipSelectionManager : MonoBehaviour
{
    //This script is handling which ship is being selected for the gameplay
    public static ShipSelectionManager Instance;

    public ShipDragMovement selectedDragMovement;

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        HandleSelection();
        HandleMovementInput();
    }

    void HandleSelection()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                ShipDragMovement ship = hit.collider.GetComponent<ShipDragMovement>();
                if (ship != null)
                {
                    SelectShip(ship);
                }
            }
        }
    }

    void HandleMovementInput()
    {
        if (selectedDragMovement == null) return;
        selectedDragMovement.HandleInput();
    }

    public void SelectShip(ShipDragMovement ship)
    {
        if (selectedDragMovement != null)
            selectedDragMovement.SetSelected(false);

        selectedDragMovement = ship;
        selectedDragMovement.SetSelected(true);
    }
}
