using System;
using System.Runtime.InteropServices;
using UnityEngine;

// 开启 Unsafe 模式以支持指针操作
public unsafe class SingularityBridge : MonoBehaviour
{
    // =========================================================
    // 1. 数据结构定义 (必须与 GPU 和 C++ 对齐)
    // =========================================================

    // 发送给 Shader 的精简数据 (11个 float = 44 bytes)
    // 注意：StructLayout 保证内存排列紧凑
    [StructLayout(LayoutKind.Sequential)]
    public struct RenderData
    {
        public Vector3 Position;
        public Vector3 Scale;
        public Vector4 Color;
    }

    // C++ 传过来的物理数据
    [StructLayout(LayoutKind.Sequential)]
    public struct RigidBodyComponentNative
    {
        public long px, py, pz; // Fixed64 位置
        public long vx, vy, vz; // Fixed64 速度
        public long Radius;     // 半径
        public int NextInGrid;  // 链表指针
    }

    // =========================================================
    // 2. 核心变量配置
    // =========================================================

    [Header("Engine Config")]
    [Tooltip("生成的方块数量")]
    public int EntityCount = 10000; // 默认一万个

    [Header("Rendering Resources (必填)")]
    public Mesh InstanceMesh;       // 必须拖入 Cube
    public Material InstanceMat;    // 必须拖入 SingularityInstanced 材质
    public Vector3 BaseScale = Vector3.one;

    [Header("Debug Info (只读)")]
    public float TotalSizeMB = 256f;       // 兼容 Visualizer
    public float MemoryUsageRatio = 0.1f;  // 兼容 Visualizer

    // =========================================================
    // 3. 内部管线变量
    // =========================================================

    private IntPtr _contextRawPtr;          // C++ 引擎指针
    private ComputeBuffer _renderBuffer;    // GPU 数据仓库
    private ComputeBuffer _argsBuffer;      // 绘制命令书
    private RenderData[] _tempRenderArray;  // CPU 临时中转站
    private uint[] _args = new uint[5] { 0, 0, 0, 0, 0 };

    // 缓存 Shader 属性 ID，提升性能
    private static readonly int ShaderPropRenderBuffer = Shader.PropertyToID("_RenderBuffer");

    // =========================================================
    // 4. DLL 接口引入
    // =========================================================

    // 如果还没生成 DLL，这些函数暂时不会被调用，防止启动崩溃
    [DllImport("Singularity_Core")]
    private static extern IntPtr Singularity_Init(ulong memorySize);

    [DllImport("Singularity_Core")]
    private static extern void Singularity_UpdatePhysics(IntPtr ctx, float dt);

    [DllImport("Singularity_Core")]
    private static extern void Singularity_Shutdown(IntPtr ctx);

    // =========================================================
    // 5. 生命周期逻辑
    // =========================================================

    void Start()
    {
        Debug.Log("🚀 Singularity Engine: 启动中...");

        // A. 自动检查资源 (防呆设计)
        if (InstanceMesh == null)
        {
            Debug.LogError($"❌【严重错误】{name} 上的 Instance Mesh 没填！系统尝试自动加载默认 Cube...");
            // 尝试自救：创建一个临时的 Cube 偷它的 Mesh
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            InstanceMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(temp);
        }

        if (InstanceMat == null)
        {
            Debug.LogError($"❌【严重错误】{name} 上的 Instance Mat 没填！渲染将无法进行！");
            return; // 材质没救了，直接退出 Start，避免后面报错
        }

        // B. 初始化 C++ 核心 (带 Try-Catch 防止 DLL 找不到就崩溃)
        try
        {
            // 申请 256MB 内存
            _contextRawPtr = Singularity_Init(256 * 1024 * 1024);
            Debug.Log($"✅ C++ 核心已连接。指针地址: {_contextRawPtr}");
        }
        catch (DllNotFoundException)
        {
            Debug.LogError("⚠️ 找不到 Singularity_Core.dll！请检查 Plugins 文件夹。将运行在【纯演示模式】。");
            _contextRawPtr = IntPtr.Zero;
        }

        // C. 初始化 GPU 缓冲区
        _renderBuffer = new ComputeBuffer(EntityCount, Marshal.SizeOf<RenderData>());
        _argsBuffer = new ComputeBuffer(1, _args.Length * sizeof(uint), ComputeBufferType.IndirectArguments);
        _tempRenderArray = new RenderData[EntityCount]; // C# 数组初始化

        // D. 预填充一些随机数据 (防止一开始黑屏)
        for (int i = 0; i < EntityCount; i++)
        {
            _tempRenderArray[i].Position = UnityEngine.Random.insideUnitSphere * 50f;
            _tempRenderArray[i].Scale = BaseScale;
            _tempRenderArray[i].Color = Color.white;
        }
    }

    void Update()
    {
        // 🛡️ 终极防御：如果资源缺失，直接跳过渲染，绝不报错
        if (InstanceMesh == null || InstanceMat == null || _renderBuffer == null) return;

        // 1. 物理模拟 (如果 C++ 活着)
        if (_contextRawPtr != IntPtr.Zero)
        {
            Singularity_UpdatePhysics(_contextRawPtr, Time.deltaTime);

            // TODO: 这里未来会读取 C++ 内存更新 _tempRenderArray
            // 今天我们先看静态的或者简单的 C# 动画，确保管线通畅
            UpdateDemoAnimation();
        }
        else
        {
            // 如果 C++ 没连上，我们也让方块动一动，证明渲染是好的
            UpdateDemoAnimation();
        }

        // 2. 上传数据到 GPU
        _renderBuffer.SetData(_tempRenderArray);
        InstanceMat.SetBuffer(ShaderPropRenderBuffer, _renderBuffer);

        // 3. 设置间接绘制参数 (Indirect Draw Args)
        // [0] = 每个 Mesh 的索引数
        // [1] = 实例数量 (画多少个)
        // [2] = 索引偏移
        // [3] = 顶点偏移
        // [4] = 实例偏移
        _args[0] = (uint)InstanceMesh.GetIndexCount(0);
        _args[1] = (uint)EntityCount;
        _args[2] = (uint)InstanceMesh.GetIndexStart(0);
        _args[3] = (uint)InstanceMesh.GetBaseVertex(0);
        _argsBuffer.SetData(_args);

        // 4. 发起绘制指令！ (One Draw Call)
        Graphics.DrawMeshInstancedIndirect(
            InstanceMesh,
            0,
            InstanceMat,
            new Bounds(Vector3.zero, Vector3.one * 1000f), // 巨大的包围盒防止被剔除
            _argsBuffer
        );
    }

    // 一个简单的演示动画，让方块上下浮动
    void UpdateDemoAnimation()
    {
        float time = Time.time;
        for (int i = 0; i < EntityCount; i++)
        {
            // 确保我们在修改 position！
            var pos = _tempRenderArray[i].Position;

            // 让它们炸开！如果之前都在 0,0,0，这里会让它们根据 ID 散开
            float x = (i % 100) * 1.5f;
            float z = (i / 100) * 1.5f;

            pos.x = x - 75f; // 居中
            pos.z = z - 75f;
            pos.y = Mathf.Sin(time + x * 0.1f) * 5f;

            _tempRenderArray[i].Position = pos;
            _tempRenderArray[i].Color = Vector4.Lerp(Color.blue, Color.cyan, Mathf.PingPong(time + i * 0.001f, 1f));
        }
    }

    void OnDestroy()
    {
        // 优雅退出
        if (_contextRawPtr != IntPtr.Zero) Singularity_Shutdown(_contextRawPtr);

        _renderBuffer?.Release();
        _argsBuffer?.Release();

        Debug.Log("🛑 Singularity Engine: 已关闭资源释放完毕。");
    }
}