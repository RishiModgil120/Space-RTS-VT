using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(LineRenderer))]
[RequireComponent(typeof(Rigidbody))]
public class ShipDragMovement : MonoBehaviour
{
    public float moveSpeed = 10f;
    public float rotationSpeed = 5f;
    public GameObject directionMarkerPrefab;
    private Rigidbody rb;
    private LineRenderer lineRenderer;
    private List<Vector3> pathPoints = new List<Vector3>();
    private List<GameObject> markers = new List<GameObject>();

    private Vector3 currentFacing = Vector3.forward;
    private Vector3 dragStartPoint;
    private Transform lockedEnemy;
    private Coroutine followCoroutine;

    private bool isDragging = false;
    public bool isSelected = false;
    public GameObject selectionIndicator;
    public void SetSelected(bool selected)
    {
        isSelected = selected;

        if (selectionIndicator != null)
            selectionIndicator.SetActive(selected);
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = 0;
        lineRenderer.startWidth = 0.05f;
        lineRenderer.endWidth = 0.05f;
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        lineRenderer.enabled = false;
    }

    private void AddPathPoint(Vector3 point)
    {
        pathPoints.Add(point);

        if (directionMarkerPrefab != null)
        {
            GameObject marker = Instantiate(directionMarkerPrefab, point, Quaternion.identity);
            markers.Add(marker);
        }
    }

    public void HandleInput()
    {
        Plane plane = new Plane(Vector3.up, Vector3.zero);
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (!plane.Raycast(ray, out float enter)) return;
        Vector3 mousePos = ray.GetPoint(enter);
        Ray shipRay = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(shipRay, out RaycastHit hit, 100f))
        {
            if (hit.collider.gameObject == this.gameObject) return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            isDragging = true;
            dragStartPoint = mousePos;

            if (!Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift))
            {
                ClearPath();
            }

            AddPathPoint(mousePos);
            lineRenderer.enabled = true;
        }

        if (isDragging && Input.GetMouseButton(0))
        {
            Vector3 dragDir = mousePos - dragStartPoint;
            if (dragDir.magnitude > 0.05f)
                currentFacing = dragDir.normalized;

            Ray cursorRay = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(cursorRay, out RaycastHit hitEnemy, 100f, LayerMask.GetMask("Enemy")))
                lockedEnemy = hitEnemy.transform;
            else
                lockedEnemy = null;

            UpdateLineRenderer(mousePos);
        }
        if (isDragging && Input.GetMouseButtonUp(0))
        {
            isDragging = false;
            if (!Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift))
            {
                if (followCoroutine != null)
                {
                    StopCoroutine(followCoroutine);
                    followCoroutine = null;
                }
            }

            if (followCoroutine != null)
            {
                StopCoroutine(followCoroutine);
                followCoroutine = null;
            }

            followCoroutine = StartCoroutine(FollowPathRoutine());
        }

    }




    private void UpdateLineRenderer(Vector3 cursorPos)
    {
        int count = pathPoints.Count;
        lineRenderer.positionCount = count + 1;

        for (int i = 0; i < count; i++)
            lineRenderer.SetPosition(i, pathPoints[i]);

        if (count == 0) return;

        Vector3 lastPoint = pathPoints[count - 1];

        if (lockedEnemy != null)
        {
            lineRenderer.startColor = Color.red;
            lineRenderer.endColor = Color.red;
            lineRenderer.SetPosition(count, lockedEnemy.position);
        }
        else
        {
            lineRenderer.startColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            lineRenderer.endColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            lineRenderer.SetPosition(count, lastPoint + currentFacing * 2f);
        }
    }


    private IEnumerator FollowPathRoutine()
    {
        int currentWaypointIndex = 0;

        while (currentWaypointIndex < pathPoints.Count)
        {
            Vector3 target = pathPoints[currentWaypointIndex];
            GameObject currentMarker = (currentWaypointIndex < markers.Count) ? markers[currentWaypointIndex] : null;

            while (Vector3.Distance(transform.position, target) > 0.1f)
            {
                Vector3 moveDir = (target - transform.position).normalized;
                if (moveDir != Vector3.zero)
                {
                    Quaternion targetRot = Quaternion.LookRotation(moveDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
                }

                rb.MovePosition(Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime));
                UpdateRemainingPathRenderer(currentWaypointIndex);

                yield return null;
            }

            if (currentMarker != null)
            {
                Destroy(currentMarker);
                markers.RemoveAt(currentWaypointIndex);
            }
            pathPoints.RemoveAt(currentWaypointIndex);

        }
        if (lockedEnemy == null)
        {
            Quaternion finalRotation = Quaternion.LookRotation(currentFacing);
            while (Quaternion.Angle(transform.rotation, finalRotation) > 0.1f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, finalRotation, rotationSpeed * Time.deltaTime);
                yield return null;
            }
        }

        if (lockedEnemy != null)
        {
            lineRenderer.enabled = true;
            lineRenderer.startColor = Color.red;
            lineRenderer.endColor = Color.red;
            lineRenderer.positionCount = 2;

            while (lockedEnemy != null && lockedEnemy.gameObject.activeSelf)
            {
                Vector3 dir = (lockedEnemy.position - transform.position).normalized;
                if (dir != Vector3.zero)
                {
                    Quaternion targetRot = Quaternion.LookRotation(dir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
                }

                rb.MovePosition(Vector3.MoveTowards(transform.position, lockedEnemy.position, moveSpeed * Time.deltaTime));

                lineRenderer.SetPosition(0, transform.position);
                lineRenderer.SetPosition(1, lockedEnemy.position);

                yield return null;
            }

            lineRenderer.enabled = false;
            lockedEnemy = null;
        }

        ClearPath();
        lineRenderer.enabled = false;
    }

    private void UpdateRemainingPathRenderer(int currentWaypointIndex)
    {
        int remainingPoints = pathPoints.Count - currentWaypointIndex;
        lineRenderer.positionCount = remainingPoints;

        for (int j = 0; j < remainingPoints; j++)
        {
            lineRenderer.SetPosition(j, pathPoints[currentWaypointIndex + j]);
        }

        if (lockedEnemy != null)
        {
            lineRenderer.positionCount = remainingPoints + 1;
            lineRenderer.SetPosition(remainingPoints, lockedEnemy.position);
            lineRenderer.startColor = Color.red;
            lineRenderer.endColor = Color.red;
        }
        else
        {
            lineRenderer.positionCount = remainingPoints + 1;
            if (remainingPoints > 0)
            {
                Vector3 lastPoint = pathPoints[pathPoints.Count - 1];
                lineRenderer.SetPosition(remainingPoints, lastPoint + currentFacing * 2f);
            }
            lineRenderer.startColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            lineRenderer.endColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        }
    }
    private void ClearPath()
    {
        pathPoints.Clear();
        foreach (var m in markers) Destroy(m);
        markers.Clear();
        lineRenderer.positionCount = 0;
    }
}
