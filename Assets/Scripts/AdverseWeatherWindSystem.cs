using System.Collections.Generic;

using UnityEngine;

[System.Serializable]
public class WindLayerSettings
{
    [Header("Base Wind Layer - Turbulent Waters")]
    public Vector3 baseWindDirection = new Vector3(1, 0, 0);
    public float baseWindStrength = 8f;
    public float baseWindVariation = 0.4f;
    public float vortexStrength = 3f;
    public float vortexScale = 15f;
    public float vortexSpeed = 0.3f;
    public int vortexCount = 4;
    
    [Header("Vortex Constraint Box")]
    public Vector3 vortexBoxMin = new Vector3(-50f, -20f, -50f);
    public Vector3 vortexBoxMax = new Vector3(50f, 10f, 50f);
    
    [Header("Turbulence Layer - Marine Conditions")]
    public float turbulenceStrength = 5f;
    public float turbulenceScale = 0.08f;
    public float microTurbulenceScale = 0.3f;
    public float microTurbulenceStrength = 2f;
    public int turbulenceOctaves = 4;
    public float waterSurfaceInfluence = 2f;
    
    [Header("Marine Gust System")]
    public float gustStrength = 12f;
    public float gustFrequency = 0.5f;
    public float gustDuration = 3f;
    public float gustDecayRate = 1.5f;
    public float gustDirectionalVariation = 60f;
    public float gustVerticalComponent = 0.4f;
    
    [Header("Marine Thermals & Water Effects")]
    public float thermalStrength = 6f;
    public float thermalSize = 25f;
    public float thermalDriftSpeed = 2f;
    public int thermalCount = 7;
    public float thermalLifetime = 45f;
    public float waterSurfaceHeight = -15f;
    public float marineBoundaryLayerHeight;
}

public class AdverseWeatherWindSystem : MonoBehaviour
{
    [SerializeField] private WindLayerSettings settings;
    [SerializeField] private float cellSize = 5f;
    [SerializeField] private bool debugVisualization = false;

    [SerializeField] private Camera cam;
    
    private Dictionary<Vector3Int, WindCacheData> windCache = new Dictionary<Vector3Int, WindCacheData>();
    private List<WindGust> activeGusts = new List<WindGust>();
    private List<ThermalZone> thermalZones = new List<ThermalZone>();
    private float gustTimer = 0f;
    private float thermalSpawnTimer = 0f;
    private float currentTime;
    
    private struct WindCacheData
    {
        public Vector3 cachedWind;
        public float cacheTime;
        public const float CACHE_DURATION = 0.1f;
    }
    
    private class WindGust
    {
        public Vector3 position;
        public Vector3 direction;
        public float strength;
        public float startTime;
        public float duration;
        public float radius;
        
        public bool IsActive(float currentTime) => currentTime - startTime < duration;
        
        public float GetIntensity(float currentTime)
        {
            float elapsed = currentTime - startTime;
            if (elapsed >= duration) return 0f;
            float normalizedTime = elapsed / duration;
            return Mathf.Exp(-normalizedTime * 3f);
        }
    }
    
    private class ThermalZone
    {
        public Vector3 position;
        public Vector3 velocity;
        public float strength;
        public float radius;
        public float spawnTime;
        public float lifetime;
        
        public bool IsAlive(float currentTime) => currentTime - spawnTime < lifetime;
        
        public void Update(float deltaTime)
        {
            position += velocity * deltaTime;
        }
    }
    
    void Start()
    {
        if (settings == null) settings = new WindLayerSettings();
        
        SpawnInitialThermals();
    }
    
    void Update()
    {
        currentTime = Time.time;
        UpdateGustSystem();
        UpdateThermalSystem();
        
        if (Time.frameCount % 60 == 0) CleanupWindCache();
    }
    
    public Vector3 GetWindForceAtPosition(Vector3 position)
    {
        Vector3Int gridPos = WorldToGrid(position);
        
        if (windCache.TryGetValue(gridPos, out WindCacheData cacheData))
        {
            if (currentTime - cacheData.cacheTime < WindCacheData.CACHE_DURATION)
                return cacheData.cachedWind;
        }
        
        Vector3 totalWind = CalculateWindAtPosition(position);
        
        windCache[gridPos] = new WindCacheData
        {
            cachedWind = totalWind,
            cacheTime = currentTime
        };
        
        return totalWind;
    }
    
    private Vector3 CalculateWindAtPosition(Vector3 position)
    {
        Vector3 wind = Vector3.zero;
        wind += CalculateBaseWind(position);
        wind += CalculateTurbulence(position);
        wind += CalculateGustWind(position);
        wind += CalculateThermalWind(position);
        return wind;
    }
    
    private Vector3 CalculateBaseWind(Vector3 position)
    {
        float heightFactor = Mathf.Clamp01((position.y - settings.waterSurfaceHeight) / settings.marineBoundaryLayerHeight);
        float baseStrength = settings.baseWindStrength * (0.3f + 0.7f * heightFactor);
        
        float variation = Mathf.PerlinNoise(position.x * 0.02f + currentTime * 0.15f, position.z * 0.02f);
        variation = (variation - 0.5f) * settings.baseWindVariation;
        
        Vector3 baseWind = settings.baseWindDirection.normalized * baseStrength * (1f + variation);
        Vector3 vortexWind = CalculateVortexWind(position);
        
        return baseWind + vortexWind;
    }
    
    private bool IsPositionInVortexBox(Vector3 position)
    {
        return position.x >= settings.vortexBoxMin.x && position.x <= settings.vortexBoxMax.x &&
               position.y >= settings.vortexBoxMin.y && position.y <= settings.vortexBoxMax.y &&
               position.z >= settings.vortexBoxMin.z && position.z <= settings.vortexBoxMax.z;
    }
    
    private Vector3 CalculateVortexWind(Vector3 position)
    {
        if (!IsPositionInVortexBox(position))
            return Vector3.zero;
            
        Vector3 totalVortex = Vector3.zero;
        
        for (int i = 0; i < settings.vortexCount; i++)
        {
            float offsetX = i * 47.3f;
            float offsetZ = i * 71.7f;
            float timeOffset = i * 23.1f + currentTime * settings.vortexSpeed;
            
            Vector3 boxCenter = (settings.vortexBoxMin + settings.vortexBoxMax) * 0.5f;
            Vector3 boxSize = settings.vortexBoxMax - settings.vortexBoxMin;
            
            Vector2 vortexCenter = new Vector2(
                boxCenter.x + Mathf.Sin(timeOffset * 0.1f) * boxSize.x * 0.3f + offsetX * 0.1f,
                boxCenter.z + Mathf.Cos(timeOffset * 0.13f) * boxSize.z * 0.3f + offsetZ * 0.1f
            );
            
            vortexCenter.x = Mathf.Clamp(vortexCenter.x, settings.vortexBoxMin.x, settings.vortexBoxMax.x);
            vortexCenter.y = Mathf.Clamp(vortexCenter.y, settings.vortexBoxMin.z, settings.vortexBoxMax.z);
            
            Vector2 posXZ = new Vector2(position.x, position.z);
            Vector2 toVortex = posXZ - vortexCenter;
            float distanceToVortex = toVortex.magnitude;
            
            if (distanceToVortex < settings.vortexScale)
            {
                float influence = 1f - (distanceToVortex / settings.vortexScale);
                influence = Mathf.Pow(influence, 1.5f);
                
                Vector2 tangent = new Vector2(-toVortex.y, toVortex.x).normalized;
                float rotationNoise = Mathf.PerlinNoise(position.x * 0.05f + timeOffset, position.z * 0.05f);
                float rotationSpeed = 0.5f + rotationNoise;
                
                float heightInfluence = 1f - Mathf.Clamp01((position.y - settings.waterSurfaceHeight) / 10f);
                
                Vector3 vortexForce = new Vector3(tangent.x, 0f, tangent.y);
                vortexForce *= settings.vortexStrength * influence * rotationSpeed * heightInfluence;
                
                float verticalComponent = Mathf.Sin(distanceToVortex * 0.3f + timeOffset) * 0.3f;
                vortexForce.y += verticalComponent * settings.vortexStrength * influence;
                
                totalVortex += vortexForce;
            }
        }
        
        return totalVortex;
    }
    
    private Vector3 CalculateTurbulence(Vector3 position)
    {
        float heightFactor = Mathf.Clamp01((position.y - settings.waterSurfaceHeight) / settings.marineBoundaryLayerHeight);
        float marineIntensity = 1f + (1f - heightFactor) * settings.waterSurfaceInfluence;
        
        Vector3 turbulence = Vector3.zero;
        float largeMagnitude = 1f;
        
        for (int i = 0; i < settings.turbulenceOctaves; i++)
        {
            float scale = settings.turbulenceScale * Mathf.Pow(2f, i);
            float timeOffset = currentTime * (0.3f + i * 0.1f);
            
            turbulence.x += (Mathf.PerlinNoise(position.x * scale + timeOffset, position.z * scale + timeOffset * 0.7f) - 0.5f) * largeMagnitude;
            turbulence.y += (Mathf.PerlinNoise(position.y * scale * 0.5f, position.x * scale + timeOffset * 1.1f) - 0.5f) * largeMagnitude;
            turbulence.z += (Mathf.PerlinNoise(position.z * scale + timeOffset * 0.9f, position.y * scale * 0.3f) - 0.5f) * largeMagnitude;
            
            largeMagnitude *= 0.6f;
        }
        
        turbulence *= settings.turbulenceStrength * marineIntensity;
        
        float microTimeOffset = currentTime * 1.2f;
        float choppyScale = settings.microTurbulenceScale;
        float sharpness = 2f;
        
        float microX = Mathf.PerlinNoise(position.x * choppyScale + microTimeOffset, position.z * choppyScale + microTimeOffset * 0.8f);
        float microY = Mathf.PerlinNoise(position.y * choppyScale * 0.7f, position.x * choppyScale + microTimeOffset * 1.3f);
        float microZ = Mathf.PerlinNoise(position.z * choppyScale + microTimeOffset * 1.1f, position.y * choppyScale * 0.5f);
        
        microX = Mathf.Sign(microX - 0.5f) * Mathf.Pow(Mathf.Abs(microX - 0.5f) * 2f, sharpness);
        microY = Mathf.Sign(microY - 0.5f) * Mathf.Pow(Mathf.Abs(microY - 0.5f) * 2f, sharpness);
        microZ = Mathf.Sign(microZ - 0.5f) * Mathf.Pow(Mathf.Abs(microZ - 0.5f) * 2f, sharpness);
        
        turbulence += new Vector3(microX, microY, microZ) * settings.microTurbulenceStrength * marineIntensity;
        
        if (position.y < settings.waterSurfaceHeight + 5f)
        {
            float shearIntensity = 1f - Mathf.Clamp01((position.y - settings.waterSurfaceHeight) / 5f);
            Vector3 shear = new Vector3(
                Mathf.Sin(position.x * 0.1f + currentTime * 2f) * shearIntensity,
                0f,
                Mathf.Cos(position.z * 0.1f + currentTime * 1.8f) * shearIntensity
            );
            turbulence += shear;
        }
        
        return turbulence;
    }
    
    private Vector3 CalculateGustWind(Vector3 position)
    {
        Vector3 gustWind = Vector3.zero;
        
        foreach (var gust in activeGusts)
        {
            if (!gust.IsActive(currentTime)) continue;
            
            float distance = Vector3.Distance(position, gust.position);
            if (distance > gust.radius) continue;
            
            float distanceFalloff = 1f - (distance / gust.radius);
            distanceFalloff = Mathf.Pow(distanceFalloff, 2f);
            
            float timeIntensity = gust.GetIntensity(currentTime);
            float totalIntensity = distanceFalloff * timeIntensity * gust.strength;
            
            gustWind += gust.direction * totalIntensity;
        }
        
        return gustWind;
    }
    
    private Vector3 CalculateThermalWind(Vector3 position)
    {
        Vector3 thermalWind = Vector3.zero;
        
        foreach (var thermal in thermalZones)
        {
            if (!thermal.IsAlive(currentTime)) continue;
            
            float distance = Vector3.Distance(position, thermal.position);
            if (distance > thermal.radius) continue;
            
            float falloff = 1f - (distance / thermal.radius);
            falloff = Mathf.Pow(falloff, 1.5f);
            
            float age = currentTime - thermal.spawnTime;
            float ageIntensity = Mathf.Clamp01(1f - (age / thermal.lifetime));
            
            Vector3 thermalForce = Vector3.up * thermal.strength * falloff * ageIntensity;
            Vector3 toCenter = (thermal.position - position).normalized;
            Vector3 swirl = Vector3.Cross(toCenter, Vector3.up) * thermal.strength * 0.3f * falloff;
            
            thermalWind += thermalForce + swirl;
        }
        
        return thermalWind;
    }
    
    private void UpdateGustSystem()
    {
        gustTimer += Time.deltaTime;
        activeGusts.RemoveAll(gust => !gust.IsActive(currentTime));
        
        float gustInterval = 1f / settings.gustFrequency;
        if (gustTimer >= gustInterval)
        {
            SpawnGust();
            gustTimer = 0f;
        }
    }
    
    private void SpawnGust()
    {
        WindGust newGust = new WindGust();
        Vector3 basePos = transform.position;
        
        newGust.position = basePos + new Vector3(
            Random.Range(-80f, 80f),
            Random.Range(settings.waterSurfaceHeight, settings.waterSurfaceHeight + 25f),
            Random.Range(-80f, 80f)
        );
        
        Vector3 baseDir = settings.baseWindDirection.normalized;
        float horizontalAngle = Random.Range(-settings.gustDirectionalVariation, settings.gustDirectionalVariation);
        float verticalAngle = Random.Range(-settings.gustVerticalComponent * 30f, settings.gustVerticalComponent * 30f);
        
        newGust.direction = Quaternion.AngleAxis(horizontalAngle, Vector3.up) * baseDir;
        newGust.direction = Quaternion.AngleAxis(verticalAngle, Vector3.Cross(newGust.direction, Vector3.up)) * newGust.direction;
        newGust.direction.y += Random.Range(-settings.gustVerticalComponent, settings.gustVerticalComponent);
        newGust.direction.Normalize();
        
        newGust.strength = settings.gustStrength * Random.Range(0.6f, 1.4f);
        newGust.startTime = currentTime;
        newGust.duration = settings.gustDuration * Random.Range(0.7f, 1.3f);
        newGust.radius = Random.Range(20f, 40f);
        
        activeGusts.Add(newGust);
    }
    
    private void UpdateThermalSystem()
    {
        foreach (var thermal in thermalZones) thermal.Update(Time.deltaTime);
        thermalZones.RemoveAll(thermal => !thermal.IsAlive(currentTime));
        
        thermalSpawnTimer += Time.deltaTime;
        if (thermalZones.Count < settings.thermalCount && thermalSpawnTimer >= 5f)
        {
            SpawnThermal();
            thermalSpawnTimer = 0f;
        }
    }
    
    private void SpawnThermal()
    {
        ThermalZone thermal = new ThermalZone();
        
        thermal.position = transform.position + new Vector3(
            Random.Range(-120f, 120f),
            Random.Range(settings.waterSurfaceHeight - 2f, settings.waterSurfaceHeight + 8f),
            Random.Range(-120f, 120f)
        );
        
        Vector3 windInfluence = settings.baseWindDirection.normalized * settings.thermalDriftSpeed * 0.6f;
        Vector3 randomDrift = new Vector3(
            Random.Range(-settings.thermalDriftSpeed, settings.thermalDriftSpeed),
            Random.Range(-0.5f, 0.5f),
            Random.Range(-settings.thermalDriftSpeed, settings.thermalDriftSpeed)
        );
        thermal.velocity = windInfluence + randomDrift;
        
        thermal.strength = Random.Range(-settings.thermalStrength * 1.2f, settings.thermalStrength * 1.2f);
        if (Random.value < 0.6f) thermal.strength = -Mathf.Abs(thermal.strength);
        
        thermal.radius = settings.thermalSize * Random.Range(0.8f, 1.4f);
        thermal.spawnTime = currentTime;
        thermal.lifetime = settings.thermalLifetime * Random.Range(0.8f, 1.2f);
        
        thermalZones.Add(thermal);
    }
    
    private void SpawnInitialThermals()
    {
        for (int i = 0; i < settings.thermalCount; i++) SpawnThermal();
    }
    
    private Vector3Int WorldToGrid(Vector3 worldPos)
    {
        return new Vector3Int(
            Mathf.FloorToInt(worldPos.x / cellSize),
            Mathf.FloorToInt(worldPos.y / cellSize),
            Mathf.FloorToInt(worldPos.z / cellSize)
        );
    }
    
    private void CleanupWindCache()
    {
        var keysToRemove = new List<Vector3Int>();
        
        foreach (var kvp in windCache)
        {
            if (currentTime - kvp.Value.cacheTime > WindCacheData.CACHE_DURATION * 2f)
                keysToRemove.Add(kvp.Key);
        }
        
        foreach (var key in keysToRemove) windCache.Remove(key);
    }
    
    [Header("Debug Visualization")]
    [SerializeField] private float debugGridSpacing = 10f;
    [SerializeField] private float debugArrowScale = 0.5f;
    [SerializeField] private float debugRange = 100f;
    
    void OnDrawGizmos()
    {
        if (!debugVisualization) return;
        
        Gizmos.color = Color.magenta;
        Vector3 boxCenter = (settings.vortexBoxMin + settings.vortexBoxMax) * 0.5f;
        Vector3 boxSize = settings.vortexBoxMax - settings.vortexBoxMin;
        Gizmos.DrawWireCube(boxCenter, boxSize);
        
        
        Vector3 cameraPos = new Vector3(
            2 * Mathf.Floor(cam.transform.position.x/2), 
            2 * Mathf.Floor(cam.transform.position.y/2), 
            2 * Mathf.Floor(cam.transform.position.z/2)
        );
        
        int gridCount = Mathf.CeilToInt(debugRange / debugGridSpacing);
        Vector3 startPos = cameraPos - Vector3.one * (gridCount * debugGridSpacing * 0.5f);
        
        for (int x = 0; x <= gridCount; x++)
        {
            for (int y = 0; y <= gridCount; y++)
            {
                for (int z = 0; z <= gridCount; z++)
                {
                    Vector3 samplePos = startPos + new Vector3(x * debugGridSpacing, y * debugGridSpacing, z * debugGridSpacing);
                    
                    if (Vector3.Distance(samplePos, cameraPos) > debugRange) continue;
                    
                    Vector3 windForce = Application.isPlaying ? GetWindForceAtPosition(samplePos) : CalculateWindAtPosition(samplePos);
                    if (windForce.magnitude < 0.1f) continue;
                    
                    Color arrowColor = GetWindColor(windForce.magnitude);
                    DrawWindArrow(samplePos, windForce * debugArrowScale, arrowColor);
                }
            }
        }
        
        foreach (var thermal in thermalZones)
        {
            if (thermal.IsAlive(currentTime) && Vector3.Distance(thermal.position, cameraPos) <= debugRange)
            {
                Gizmos.color = thermal.strength > 0 ? Color.yellow : Color.cyan;
                Gizmos.DrawWireSphere(thermal.position, thermal.radius);
            }
        }
        
        foreach (var gust in activeGusts)
        {
            if (gust.IsActive(currentTime) && Vector3.Distance(gust.position, cameraPos) <= debugRange)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(gust.position, gust.radius);
            }
        }
    }
    
    private Color GetWindColor(float windMagnitude)
    {
        if (windMagnitude < 10f) return Color.Lerp(Color.blue, Color.green, windMagnitude / 2f);
        else if (windMagnitude < 25f) return Color.Lerp(Color.green, Color.yellow, (windMagnitude - 2f) / 3f);
        else if (windMagnitude < 50f) return Color.Lerp(Color.yellow, Color.red, (windMagnitude - 5f) / 5f);
        else return Color.red;
    }
    
    private void DrawWindArrow(Vector3 position, Vector3 direction, Color color)
    {
        if (direction.magnitude < 0.01f) return;
        
        Gizmos.color = color;
        Vector3 endPoint = position + direction;
        Gizmos.DrawLine(position, endPoint);
        
        if (direction.magnitude > 0.5f)
        {
            Vector3 arrowDir = direction.normalized;
            Vector3 right = Vector3.Cross(arrowDir, Vector3.up).normalized;
            Vector3 up = Vector3.Cross(right, arrowDir).normalized;
            
            if (right.magnitude < 0.1f)
            {
                right = Vector3.Cross(arrowDir, Vector3.forward).normalized;
                up = Vector3.Cross(right, arrowDir).normalized;
            }
            
            float arrowHeadSize = Mathf.Min(direction.magnitude * 0.3f, 2f);
            
            Vector3 arrowHead1 = endPoint - arrowDir * arrowHeadSize + right * arrowHeadSize * 0.5f;
            Vector3 arrowHead2 = endPoint - arrowDir * arrowHeadSize - right * arrowHeadSize * 0.5f;
            Vector3 arrowHead3 = endPoint - arrowDir * arrowHeadSize + up * arrowHeadSize * 0.5f;
            Vector3 arrowHead4 = endPoint - arrowDir * arrowHeadSize - up * arrowHeadSize * 0.5f;
            
            Gizmos.DrawLine(endPoint, arrowHead1);
            Gizmos.DrawLine(endPoint, arrowHead2);
            Gizmos.DrawLine(endPoint, arrowHead3);
            Gizmos.DrawLine(endPoint, arrowHead4);
        }
    }
}