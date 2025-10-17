using UnityEngine;

public class Ship : MonoBehaviour
{
    public Transform centerPoint;   
    public float orbitRadius = 5f;  
    public float orbitSpeed = 10f;  

    private float angle = 0f;

    //This script is used for basic enemy ship movement, which is orbiting around a fixed center point
    void Update()
    {
        if (centerPoint == null) return;

        angle += orbitSpeed * Time.deltaTime;
        if (angle >= 360f) angle -= 360f;

        float rad = angle * Mathf.Deg2Rad;
        Vector3 newPos = centerPoint.position + new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * orbitRadius;
        transform.position = newPos;
        transform.LookAt(centerPoint.position);
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Player")){
            gameObject.SetActive(false);    
        }
    }
}
