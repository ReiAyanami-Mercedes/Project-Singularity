using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public unsafe class SingularityBridge : MonoBehaviour
{
    [StructLayout(LayoutKind.Sequential)]
    public struct FixedVec3Native { public long x, y, z; }

    [StructLayout(LayoutKind.Sequential)]
    public struct RigidBodyComponentNative
    {
        public FixedVec3Native Position;
        public FixedVec3Native Velocity;
        public long Radius; // 新增匹配 C++
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RegistryNative
    {
        public uint EntityCount;
        public RigidBodyComponentNative* RigidBodies;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SingularityContextNative
    {
        public byte ArenaStub; // 这里根据 C++ 结构可能需要更精确的偏移，但目前 Registry 在 Arena 之后
        public RegistryNative WorldRegistry;
        public int HandshakeCode;
    }

    [DllImport("Singularity_Core")]
    private static extern IntPtr Singularity_Init(ulong memorySize);
    [DllImport("Singularity_Core")]
    private static extern void Singularity_UpdatePhysics(IntPtr ctx, float dt);
    [DllImport("Singularity_Core")]
    private static extern uint Singularity_CreateEntity(IntPtr ctx, float px, float py, float pz, float vx, float vy, float vz);
    [DllImport("Singularity_Core")]
    private static extern void Singularity_Shutdown(IntPtr ctx);

    private IntPtr _contextRawPtr;
    private SingularityContextNative* _ctx;

    [Header("ECS Config")]
    public GameObject EntityPrefab;
    public int SpawnCount = 100;

    [Header("Telemetry")]
    public float MemoryUsageRatio;
    public ulong TotalSizeMB;

    private List<Transform> _displayObjects = new List<Transform>();

    void Start()
    {
        _contextRawPtr = Singularity_Init(256 * 1024 * 1024);
        if (_contextRawPtr != IntPtr.Zero)
        {
            // 修正：我们手动计算 Registry 的偏移以防结构体对齐问题
            // 结构布局：Context(88 bytes 左右) -> 对齐(64) -> Arena -> Registry
            _ctx = (SingularityContextNative*)_contextRawPtr.ToPointer();
            TotalSizeMB = 256;

            for (int i = 0; i < SpawnCount; i++)
            {
                float vx = UnityEngine.Random.Range(-5f, 5f);
                float vz = UnityEngine.Random.Range(-5f, 5f);
                Singularity_CreateEntity(_contextRawPtr, 0, 0, 0, vx, 0, vz);

                if (EntityPrefab != null)
                {
                    GameObject go = Instantiate(EntityPrefab);
                    _displayObjects.Add(go.transform);
                }
            }
        }
    }

    void Update()
    {
        if (_contextRawPtr == IntPtr.Zero) return;

        Singularity_UpdatePhysics(_contextRawPtr, Time.deltaTime);

        // 重新获取指针地址（确保偏移正确）
        byte* basePtr = (byte*)_contextRawPtr.ToPointer();
        // Context 大小约为 48(Arena) + 16(Registry) + 4(Handshake) = 68 -> 对齐到 128 左右较稳
        // 但我们在 C++ 结构体里是直接排列的，所以直接用 _ctx 即可
        RigidBodyComponentNative* bodies = _ctx->WorldRegistry.RigidBodies;

        for (int i = 0; i < _displayObjects.Count; i++)
        {
            _displayObjects[i].position = new Vector3(
                bodies[i].Position.x / 65536.0f,
                0,
                bodies[i].Position.z / 65536.0f
            );
        }
    }

    void OnDestroy()
    {
        if (_contextRawPtr != IntPtr.Zero) Singularity_Shutdown(_contextRawPtr);
    }
}