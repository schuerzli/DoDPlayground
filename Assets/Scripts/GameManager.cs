using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

[System.Serializable]
public class Entities
{
    public enum EntityType
    {
        Asteroid,
        Drone,
    }

    public Material material;
    public Mesh mesh;
    public int maxInstanceCount;
    public int instanceCount;
    public float spawnRadius = 10;
    public EntityType entityType;

    [System.NonSerialized] public ComputeBuffer positionBuffer;
    [System.NonSerialized] public ComputeBuffer sizesBuffer;
    [System.NonSerialized] public GraphicsBuffer argsBuf;
    [System.NonSerialized] public GraphicsBuffer.IndirectDrawIndexedArgs[] argsBufArray;
    [System.NonSerialized] public RenderParams rp;
    public const int commandCount = 1;

    [System.NonSerialized] public NativeArray<float3> positions;
    [System.NonSerialized] public NativeArray<float3> velocities;
    [System.NonSerialized] public NativeArray<float>  resourceAmount;
    [System.NonSerialized] public NativeArray<float>  renderScale;
    [System.NonSerialized] public NativeArray<int>    target;
    [System.NonSerialized] public NativeArray<int>    marked;
    [System.NonSerialized] public NativeArray<int>    free;
    public int markedCount = 0;
    public int freeCount   = 0;

    public void OnDestroy()
    {
        argsBuf?.Release();
        argsBuf = null;
        positionBuffer?.Release();
        positionBuffer = null;
        positions.Dispose();
    }

    public void Init(int maxInstanceCount)
    {
        this.maxInstanceCount = maxInstanceCount;

        OnDestroy();

        argsBuf        = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, commandCount, GraphicsBuffer.IndirectDrawIndexedArgs.size);
        argsBufArray   = new GraphicsBuffer.IndirectDrawIndexedArgs[commandCount];

        // Setup render args
        argsBufArray[0].startInstance   = 0;
        argsBufArray[0].instanceCount   = (uint)instanceCount;
        argsBufArray[0].startIndex      = 0;
        argsBufArray[0].baseVertexIndex = 0;
        argsBufArray[0].indexCountPerInstance = mesh.GetIndexCount(0);

        //argsBufArray[1].startInstance   = 51;
        //argsBufArray[1].instanceCount   = MaxInstanceCount;
        //argsBufArray[1].startIndex      = 0;
        //argsBufArray[1].baseVertexIndex = 0;
        //argsBufArray[1].indexCountPerInstance = mesh.GetIndexCount(0);

        // Setup structured buffer for positions ...
        positions      = new NativeArray<float3>(maxInstanceCount, Allocator.Persistent);
        velocities     = new NativeArray<float3>(maxInstanceCount, Allocator.Persistent);
        resourceAmount = new NativeArray<float>(maxInstanceCount,  Allocator.Persistent);
        renderScale    = new NativeArray<float>(maxInstanceCount,  Allocator.Persistent);
        target         = new NativeArray<int>(maxInstanceCount,    Allocator.Persistent);

        marked         = new NativeArray<int>(maxInstanceCount,    Allocator.Persistent);
        free           = new NativeArray<int>(maxInstanceCount,    Allocator.Persistent);

        for (int i = 0; i < maxInstanceCount; ++i)
        {
            target[i] = -1;
        }

        positionBuffer = new ComputeBuffer(maxInstanceCount, sizeof(float) * 3, ComputeBufferType.Structured);
        sizesBuffer    = new ComputeBuffer(maxInstanceCount, sizeof(float), ComputeBufferType.Structured);
        material.SetBuffer("_Positions", positionBuffer);
        material.SetBuffer("_Sizes",     sizesBuffer);

        rp             = new RenderParams(material);
        rp.worldBounds = new Bounds(Vector3.zero, 10000 * Vector3.one); // use tighter bounds for better FOV culling
        rp.matProps    = new MaterialPropertyBlock();
    }

    public void AddInstance(float velocityScale)
    {
        if (instanceCount < maxInstanceCount)
        {
            positions[instanceCount]   = new float3(UnityEngine.Random.insideUnitCircle, 0) * spawnRadius;
            velocities[instanceCount]  = new float3(UnityEngine.Random.insideUnitCircle, 0) * velocityScale;
            renderScale[instanceCount] = 1;
            free[freeCount] = instanceCount;
            freeCount += 1;
            //Debug.Log(velocities[(int)instanceCount]);
            instanceCount += 1;
            argsBufArray[0].instanceCount = (uint)instanceCount;
        }
    }
}


//[ExecuteAlways]
public class GameManager : MonoBehaviour
{
    public Material material;
    public Mesh mesh;

    //const int MaxInstanceCount = 100_000;
    //int instanceCount = 0;
    //NativeArray<float3> positions;
    //NativeArray<float3> velocities;

    //public int instancesPerRow = 10;

    //ComputeBuffer positionBuffer;
    //GraphicsBuffer argsBuf;
    //GraphicsBuffer.IndirectDrawIndexedArgs[] argsBufArray;
    //const int commandCount = 1;
    //RenderParams rp;

    public Entities asteroids;
    public Entities drones;

    public float spawnIntervalDrones = 0.1f;
    public float spawnIntervalAsteroids = 0.1f;
    public float speedFactor = 1;
    public float boundsRadius = 10;

    public float[] resourceTiers = new float[] { 5, 10, 15 };

    Camera cam;
    void Start()
    {
        cam = Camera.main;
        asteroids.Init(maxInstanceCount: asteroids.maxInstanceCount);
        drones.Init(maxInstanceCount: drones.maxInstanceCount);

        for (int i = 0; i < asteroids.maxInstanceCount; ++i)
        {
            asteroids.AddInstance(0);
            float resourceAmount = resourceTiers[UnityEngine.Random.Range(0, resourceTiers.Length - 1)];
            asteroids.resourceAmount[i] = resourceAmount;
            asteroids.renderScale[i] = resourceAmount * 0.1f;
        }

        for (int i = 0; i < drones.maxInstanceCount; i++)
        {
            drones.AddInstance(1);
        }
    }

    void OnDestroy()
    {
        asteroids.OnDestroy();
        drones.OnDestroy();
    }

    private float spawnTimerAsteroids;
    private float spawnTimerDrones;


    void Update()
    {
        cam.orthographicSize -= Input.mouseScrollDelta.y * 10;
        if (Input.GetMouseButton(0))
        {
            cam.transform.position -= Input.mousePositionDelta;
        }

        // Asteroids update
        float boundsRadius2 = boundsRadius* boundsRadius;

        //spawnTimerAsteroids -= Time.deltaTime;
        //if (spawnTimerAsteroids <= 0)
        //{
        //    spawnTimerAsteroids += spawnTimerAsteroids;
        //    if (asteroids.instanceCount < asteroids.maxInstanceCount - 1)
        //    {
        //        asteroids.positions[asteroids.instanceCount] = float3.zero;
        //        asteroids.velocities[asteroids.instanceCount] = new float3(UnityEngine.Random.value * 2 - 1, UnityEngine.Random.value * 2 - 1, 0);
        //        //Debug.Log(velocities[(int)instanceCount]);
        //        asteroids.instanceCount += 1;
        //        asteroids.argsBufArray[0].instanceCount = (uint)asteroids.instanceCount;
        //    }
        //}
        // position update;


        // drones update
        spawnTimerDrones -= Time.deltaTime;
        if (spawnIntervalDrones > 0 && spawnTimerDrones <= 0)
        {
            spawnTimerDrones += spawnIntervalDrones;
            if (drones.instanceCount < drones.maxInstanceCount - 1)
            {
                drones.AddInstance(1);
            }
        }

        for (int i = drones.instanceCount - 1; i >= 0; --i)
        {
            //positions[i] = new float3((i % instancesPerRow) * 2f + math.sin(Time.time + i), (i / instancesPerRow) * 2f + math.cos(Time.time + i), 0);
            float3 p = drones.positions[i];

            if (drones.resourceAmount[i] > 0 || asteroids.instanceCount == 0 || (drones.target[i] < 0 && asteroids.freeCount == 0))
            {
                // fly to base
                if (math.lengthsq(p) < 1f)
                {
                    drones.resourceAmount[i] = 0;
                }
                else
                { 
                    drones.velocities[i] = math.normalize(-p);
                }
            }
            else
            { 
                // fly to target
                int target = drones.target[i];
                if (target >= 0 && target < asteroids.instanceCount)
                {
                    float3 posTarget = asteroids.positions[target];
                    float3 vToTarget = posTarget - p;
                    float distanceToTarget = math.lengthsq(vToTarget);
                    if (distanceToTarget < 0.2f)
                    {
                        drones.velocities[i] = float3.zero;
                        // mine resource
                        drones.resourceAmount[i] = 5;
                        asteroids.resourceAmount[target] -= 5;
                        asteroids.renderScale[target] -= 0.5f;
                    }
                    else
                    {
                        drones.velocities[i] = math.normalize(vToTarget);
                    }
                }
                else
                {
                    // choose target asteroid
                    int targetAsteroid = GetFreeAsteroidAndMark();
                    if (targetAsteroid >= 0)
                    {
                        drones.target[i] = targetAsteroid;
                    }
                }
            }


            p += drones.velocities[i] * Time.deltaTime * speedFactor;
            if (p.x * p.x + p.y * p.y > boundsRadius2)
            {
                DeleteEntity(drones, i);
            }
            else
            {
                drones.positions[i] = p;
            }
        }

        drones.positionBuffer.SetData(drones.positions);
        drones.sizesBuffer.SetData(drones.renderScale);
        drones.argsBuf.SetData(drones.argsBufArray);
        Graphics.RenderMeshIndirect(drones.rp, mesh, drones.argsBuf, Entities.commandCount);


        for (int i = asteroids.instanceCount - 1; i >= 0; --i)
        {
            //positions[i] = new float3((i % instancesPerRow) * 2f + math.sin(Time.time + i), (i / instancesPerRow) * 2f + math.cos(Time.time + i), 0);
            if (asteroids.resourceAmount[i] <= 0)
            {
                DeleteEntity(asteroids, i);
            }
            else
            { 
                float3 p = asteroids.positions[i];
                p += asteroids.velocities[i] * Time.deltaTime * speedFactor;
                float pLenSqr = math.dot(p, p);
                if (pLenSqr > boundsRadius2)
                {
                    float pLen = math.sqrt(pLenSqr);
                    float3 pDir = p * (1.0f / pLen);
                    float3 pLooped = -pDir * (boundsRadius - (pLen - boundsRadius));
                    asteroids.positions[i] = pLooped;
                }
                else
                {
                    asteroids.positions[i] = p;
                }
            }
        }

        asteroids.positionBuffer.SetData(asteroids.positions);
        asteroids.sizesBuffer.SetData(asteroids.renderScale);
        asteroids.argsBuf.SetData(asteroids.argsBufArray);
        Graphics.RenderMeshIndirect(asteroids.rp, mesh, asteroids.argsBuf, Entities.commandCount);
    }

    int GetFreeAsteroidAndMark()
    {
        int asteroid = -1;
        if (asteroids.freeCount > 0)
        {
            asteroids.freeCount -= 1;
            asteroid = asteroids.free[asteroids.freeCount];
            asteroids.marked[asteroids.markedCount] = asteroid;
            asteroids.markedCount += 1;
        }
        return asteroid;
    }

    void DeleteEntity(Entities entities, int deleteAt)
    {
        entities.instanceCount                -= 1;
        entities.positions[deleteAt]           = entities.positions[entities.instanceCount];
        entities.velocities[deleteAt]          = entities.velocities[entities.instanceCount];
        entities.resourceAmount[deleteAt]      = entities.resourceAmount[entities.instanceCount];
        entities.renderScale[deleteAt]         = entities.renderScale[entities.instanceCount];
        entities.target[deleteAt]              = entities.target[entities.instanceCount];
        entities.argsBufArray[0].instanceCount = (uint)entities.instanceCount;

        for (int i = entities.freeCount-1; i >= 0; --i)
        {
            if (entities.free[i] == deleteAt)
            {
                entities.freeCount -= 1;
                entities.free[i] = entities.free[entities.freeCount];
            }
        }
        for (int i = entities.markedCount - 1; i >= 0; --i)
        {
            if (entities.marked[i] == deleteAt)
            {
                entities.markedCount -= 1;
                entities.marked[i] = entities.marked[entities.markedCount];
            }
        }
    }
}
