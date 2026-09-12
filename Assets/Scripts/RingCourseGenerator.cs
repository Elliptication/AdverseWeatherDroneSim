using System.Collections;
using UnityEngine;
using System.Collections.Generic;

public class RingCourseGenerator : MonoBehaviour 
{
    [Header("Generation Settings")]
    public GameObject ringPrefab;
    public int numberOfRings = 10;
    
    [Header("Direction & Flow")]
    public Vector3 flightDirection = Vector3.forward; // Direction drone will fly THROUGH rings
    [Range(0f, 180f)] public float directionDeviation = 45f; // How much flight path can deviate
    public bool maintainForwardProgress = true; // Prevent flight path from going backwards
    [Range(0f, 1f)] public float directionConsistency = 0.7f; // How closely to follow primary flight direction
    
    [Header("Starting Configuration")]
    public Transform startPosition; // Optional start point override
    public float startRegionSize = 5f; // Size of starting area
    
    [Header("Constraints")]
    public Vector3 regionCenter = Vector3.zero;
    public Vector3 regionSize = new Vector3(50f, 20f, 50f);
    public float minDistanceBetweenRings = 8f;
    public float maxDistanceBetweenRings = 15f;
    
    [Header("Ring Properties")]
    public Vector2 ringScaleRange = new Vector2(1f, 2f);
    public bool orientRingsPerpendicular = true; // Orient rings perpendicular to flight direction
    [Range(0f, 360f)] public float ringRotationVariance = 30f; // Random rotation around flight axis
    public LayerMask obstacleLayer = 1;
    
    private List<GameObject> generatedRings = new List<GameObject>();
    private List<Vector3> ringPositions = new List<Vector3>();
    private List<Vector3> flightDirections = new List<Vector3>(); // Store direction at each ring
    private Vector3 currentFlightDirection;
    
    [ContextMenu("Generate Directional Course")]
    public void GenerateDirectionalCourse() 
    {
        ClearExistingRings();
        ringPositions.Clear();
        flightDirections.Clear();
        
        // Initialize flight direction
        currentFlightDirection = flightDirection.normalized;
        
        // Generate starting position
        Vector3 startPos = GetStartingPosition();
        ringPositions.Add(startPos);
        flightDirections.Add(currentFlightDirection);
        CreateRingAtPosition(startPos, 0);
        
        // Generate subsequent rings following flight direction
        for (int i = 1; i < numberOfRings; i++) 
        {
            Vector3 position = GenerateDirectionalPosition(i);
            if (position != Vector3.zero) 
            {
                CreateRingAtPosition(position, i);
            }
        }
        
        Debug.Log($"Generated {generatedRings.Count} rings with flight direction {flightDirection}");
    }
    
    Vector3 GetStartingPosition() 
    {
        if (startPosition != null) 
        {
            return startPosition.position;
        }
        
        // Generate start position at the "back" of the region relative to flight direction
        Vector3 backOffset = -flightDirection.normalized * (regionSize.magnitude * 0.3f);
        Vector3 startCenter = regionCenter + backOffset;
        
        // Add some randomness within start region
        Vector3 randomOffset = new Vector3(
            Random.Range(-startRegionSize, startRegionSize),
            Random.Range(-startRegionSize, startRegionSize),
            Random.Range(-startRegionSize, startRegionSize)
        );
        
        return ClampToRegion(startCenter + randomOffset);
    }
    
    Vector3 GenerateDirectionalPosition(int ringIndex) 
    {
        int maxAttempts = 100;
        Vector3 previousPosition = ringPositions[ringIndex - 1];
        
        for (int attempt = 0; attempt < maxAttempts; attempt++) 
        {
            Vector3 candidatePosition = GetNextDirectionalPosition(previousPosition, ringIndex);
            
            if (IsValidDirectionalPosition(candidatePosition, ringIndex)) 
            {
                ringPositions.Add(candidatePosition);
                flightDirections.Add(currentFlightDirection);
                return candidatePosition;
            }
        }
        
        Debug.LogWarning($"Could not find valid directional position for ring {ringIndex}");
        return Vector3.zero;
    }
    
    Vector3 GetNextDirectionalPosition(Vector3 previousPosition, int ringIndex) 
    {
        // Update current flight direction with some consistency to primary direction
        Vector3 randomDirection = Random.onUnitSphere;
        currentFlightDirection = Vector3.Slerp(randomDirection, flightDirection, directionConsistency).normalized;
        
        // Limit deviation from primary flight direction
        float angleFromPrimary = Vector3.Angle(currentFlightDirection, flightDirection);
        if (angleFromPrimary > directionDeviation) 
        {
            currentFlightDirection = Vector3.Slerp(currentFlightDirection, flightDirection, 
                (angleFromPrimary - directionDeviation) / angleFromPrimary).normalized;
        }
        
        // Ensure forward progress if required
        if (maintainForwardProgress) 
        {
            float forwardProgress = Vector3.Dot(currentFlightDirection, flightDirection);
            if (forwardProgress < 0.1f) // Minimum forward progress
            {
                currentFlightDirection = Vector3.Slerp(currentFlightDirection, flightDirection, 0.5f).normalized;
            }
        }
        
        // Generate position along flight path
        float distance = Random.Range(minDistanceBetweenRings, maxDistanceBetweenRings);
        Vector3 candidatePosition = previousPosition + currentFlightDirection * distance;
        
        return ClampToRegion(candidatePosition);
    }
    
    bool IsValidDirectionalPosition(Vector3 position, int currentIndex) 
    {
        // Standard distance checks
        for (int i = 0; i < ringPositions.Count; i++) 
        {
            float distance = Vector3.Distance(position, ringPositions[i]);
            if (distance < minDistanceBetweenRings) 
            {
                return false;
            }
        }
        
        // Check obstacle collision
        if (Physics.CheckSphere(position, 2f, obstacleLayer)) 
        {
            return false;
        }
        
        // Ensure we're making progress in the primary flight direction
        if (maintainForwardProgress && currentIndex > 2) 
        {
            Vector3 overallDirection = (position - ringPositions[0]).normalized;
            float progressAlignment = Vector3.Dot(overallDirection, flightDirection);
            
            if (progressAlignment < 0.3f) // Not enough overall progress
            {
                return false;
            }
        }
        
        return true;
    }
    
    Vector3 ClampToRegion(Vector3 position) 
    {
        position.x = Mathf.Clamp(position.x, 
            regionCenter.x - regionSize.x/2, regionCenter.x + regionSize.x/2);
        position.y = Mathf.Clamp(position.y, 
            regionCenter.y - regionSize.y/2, regionCenter.y + regionSize.y/2);
        position.z = Mathf.Clamp(position.z, 
            regionCenter.z - regionSize.z/2, regionCenter.z + regionSize.z/2);
            
        return position;
    }
    
    void CreateRingAtPosition(Vector3 position, int index) 
    {
        GameObject ring = Instantiate(ringPrefab, position, Quaternion.identity, transform);
        ring.name = $"Ring_{index:00}";
        
        // Randomize scale
        float scale = Random.Range(ringScaleRange.x, ringScaleRange.y);
        ring.transform.localScale = Vector3.one * scale;
        
        // Orient ring perpendicular to flight direction
        if (orientRingsPerpendicular && index < flightDirections.Count) 
        {
            Vector3 flightDir = flightDirections[index];
            
            // Create rotation that makes ring face the flight direction
            // The ring should be perpendicular to the flight path
            Quaternion lookRotation = Quaternion.LookRotation(flightDir);
            
            // Add random rotation around the flight axis for variety
            if (ringRotationVariance > 0) 
            {
                float randomRotation = Random.Range(-ringRotationVariance, ringRotationVariance);
                lookRotation *= Quaternion.AngleAxis(randomRotation, Vector3.forward);
            }
            
            ring.transform.rotation = lookRotation;
        }
        
        // Set ring index for detection
        RingDetector detector = ring.GetComponent<RingDetector>();
        if (detector != null) 
        {
            detector.ringIndex = index;
        }
        
        generatedRings.Add(ring);
    }
    
    void ClearExistingRings() 
    {
        foreach (GameObject ring in generatedRings) 
        {
            if (ring != null) 
            {
                DestroyImmediate(ring);
            }
        }
        generatedRings.Clear();
    }
    
    // Get the flight path for other systems (like arrow pointing)
    public Vector3[] GetFlightPath() 
    {
        return ringPositions.ToArray();
    }
    
    public Vector3 GetFlightDirectionAtRing(int ringIndex) 
    {
        if (ringIndex >= 0 && ringIndex < flightDirections.Count) 
        {
            return flightDirections[ringIndex];
        }
        return flightDirection;
    }
    
    // Visualization
    void OnDrawGizmosSelected() 
    {
        // Draw constraint region
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(regionCenter, regionSize);
        
        // Draw primary flight direction
        Gizmos.color = Color.red;
        Vector3 directionStart = regionCenter - flightDirection * 10f;
        Vector3 directionEnd = regionCenter + flightDirection * 10f;
        Gizmos.DrawRay(directionStart, flightDirection * 20f);
        DrawArrowGizmo(directionEnd, flightDirection);
        
        // Draw start position and region
        Vector3 startPos = GetStartingPosition();
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(startPos, startRegionSize);
        
        // Draw ring positions and flight path
        Gizmos.color = Color.cyan;
        for (int i = 0; i < ringPositions.Count; i++) 
        {
            // Draw ring position
            Gizmos.DrawWireSphere(ringPositions[i], 1f);
            
            // Draw flight direction through this ring
            if (i < flightDirections.Count) 
            {
                Gizmos.color = Color.blue;
                Gizmos.DrawRay(ringPositions[i], flightDirections[i] * 3f);
                
                // Draw ring orientation (perpendicular to flight)
                Vector3 perpendicular1 = Vector3.Cross(flightDirections[i], Vector3.up).normalized;
                Vector3 perpendicular2 = Vector3.Cross(flightDirections[i], perpendicular1).normalized;
                
                Gizmos.color = Color.white;
                Gizmos.DrawLine(ringPositions[i] + perpendicular1 * 2f, ringPositions[i] - perpendicular1 * 2f);
                Gizmos.DrawLine(ringPositions[i] + perpendicular2 * 2f, ringPositions[i] - perpendicular2 * 2f);
                
                Gizmos.color = Color.cyan;
            }
            
            // Draw flight path between rings
            if (i > 0) 
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawLine(ringPositions[i-1], ringPositions[i]);
            }
        }
        
        #if UNITY_EDITOR
        // Draw labels
        UnityEditor.Handles.Label(regionCenter + Vector3.up * 5f, 
            $"Flight Direction: {flightDirection}\nDeviation: {directionDeviation}°\nRings perpendicular to flight path");
        #endif
    }
    
    void DrawArrowGizmo(Vector3 position, Vector3 direction) 
    {
        Vector3 right = Vector3.Cross(direction, Vector3.up).normalized;
        if (right.magnitude < 0.1f) right = Vector3.Cross(direction, Vector3.right).normalized;
        
        Vector3 arrowHead1 = position + (direction * -2f + right * 1f);
        Vector3 arrowHead2 = position + (direction * -2f - right * 1f);
        
        Gizmos.DrawLine(position, arrowHead1);
        Gizmos.DrawLine(position, arrowHead2);
    }
}