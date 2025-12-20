# 🌌 奇点计划 (Project Singularity) - Technical Architecture

**Version:** 1.0 (The Seven Pillars)
**Core Philosophy:** Host-Device Architecture | Zero-GC | Deterministic World

---

## 📖 架构总览 (Executive Summary)

**奇点计划** 是一个旨在探索游戏引擎技术边界的高性能混合架构。它不依赖现有引擎的黑盒机制，而是将 Unity 作为宿主，通过 **C++ 原生核心** 接管所有计算密集型任务。

该架构由 **七大核心系统** 组成，旨在单机硬件上实现百万级实体的物理模拟与 **法环级 (Elden Ring-tier)** 的无限过程化世界生成。

---

## 🩸 I. 血管系统：寒霜级线性内存 (The Vascular System)
> **技术来源:** EA Frostbite Engine / EASTL
> **核心目标:** 0 GC (Garbage Collection) 与极致的缓存命中率。

* **技术原理:** **双端堆栈线性分配器 (Double-Ended Stack Linear Allocator)**
    * **Arena:** 预分配 1GB+ 物理内存。
    * **Bottom:** 存活时间 > 1 帧的对象（世界地图、PCG 地形数据）。
    * **Top:** 存活时间 = 1 帧的对象（物理碰撞结果、剔除列表）。
* **奇点优势:**
    * 每帧结束只需重置 Top 指针。
    * 内存布局绝对连续，极大降低 CPU Cache Miss。

## 🧠 II. 大脑系统：守望级确定性逻辑 (The Brain)
> **技术来源:** Overwatch (Blizzard) / Factorio
> **核心目标:** 跨平台一致性与“时间回溯”能力。

* **技术原理:** **定点数 ECS (Fixed-Point ECS)**
    * **确定性数学库:** 自研 `sFixed64` 类型，替代 `float/double`，保证 Intel/AMD/ARM 计算结果二进制一致。
    * **逻辑帧分离:** 逻辑以 60Hz 恒定步进，渲染帧率任意波动不影响物理结果。
* **奇点优势:**
    * 支持 **回滚网络架构 (Rollback Netcode)**。
    * 支持 **完美回放 (Perfect Replay)**：仅需记录玩家输入种子，即可重现整个宇宙的历史。

## 💪 III. 肌肉系统：毁灭级 SIMD 物理 (The Muscle)
> **技术来源:** DOOM Eternal (id Tech 7) / Unity DOTS
> **核心目标:** 榨干 CPU AVX2 指令集性能。

* **技术原理:** **无分支宽向量计算 (Branchless Wide-Vector Computing)**
    * **SoA 布局:** 数据在内存中以 `[XXXX, YYYY, ZZZZ]` 排列。
    * **SIMD:** 单指令处理 8 个实体的运动积分与碰撞检测。
    * **无分支逻辑:** 使用位运算 (`& | ^`) 代替 `if-else`，避免 CPU 流水线预测失败。
* **奇点优势:**
    * 单核支撑 50,000+ 动态刚体互斥。

## 💃 IV. 神经系统：顽皮狗级惯性动作 (The Nervous System)
> **技术来源:** The Last of Us Part II / For Honor
> **核心目标:** 消除动作切换的生硬感与混合开销。

* **技术原理:** **惯性化插值 (Inertialization)**
    * **非线性过渡:** 记录骨骼的角速度和位置，使用五次多项式曲线将骨骼“甩”到目标姿态。
    * **Motion Matching:** 在高维空间搜索最匹配的动作帧。
* **奇点优势:**
    * 无缝衔接急停、转身等高动态动作，开销仅为传统状态机的 1/10。

## 👁️ V. 皮肤系统：对马岛级 GPU 渲染 (The Skin)
> **技术来源:** Ghost of Tsushima / Assassin's Creed
> **核心目标:** 让 GPU 全权接管渲染流程。

* **技术原理:** **GPU 驱动管线 (GPU-Driven Pipeline)**
    * **Indirect Draw:** C++ 直接写入 `ComputeBuffer`，GPU 直接读取并渲染，CPU 0 DrawCall 开销。
    * **Compute Culling:** GPU 自行剔除视锥体外和被遮挡的物体。
    * **ZZZ 风格化:** 集成硬阴影、边缘光与 PBR 的混合 Shader。
* **奇点优势:**
    * 渲染 100 万个植被/建筑块，CPU 负载几乎为零。

## 🕸️ VI. 中枢系统：寒霜级帧图 (The Frame Graph)
> **技术来源:** DICE Frostbite / Doom Eternal
> **核心目标:** 自动化管理复杂的渲染依赖与资源屏障。

* **技术原理:** **声明式渲染图 (Declarative Render Graph)**
    * **自动拓扑排序:** 自动分析 Physics -> Culling -> Draw 的依赖关系。
    * **资源别名 (Aliasing):** 物理计算后的显存立即释放给后处理使用，显存复用率提升 50%。
* **奇点优势:**
    * 彻底解决多线程渲染同步难题，自动生成 Barrier。

## 🌍 VII. 创世纪系统：法环级过程化生成 (The Genesis System)
> **技术来源:** Elden Ring (Terrain Tools) / Wave Function Collapse (WFC)
> **核心目标:** 基于种子生成无限、有机且逻辑自洽的开放世界。

* **技术原理:** **混合 PCG 管线 (Hybrid PCG Pipeline)**
    * **宏观地形 (Macro):** 基于 **GPU 水力侵蚀 (Hydraulic Erosion)** 模拟。不仅仅是柏林噪声，而是模拟百万年的雨水冲刷，生成真实的沟壑、河流与冲积平原。
    * **微观结构 (Micro):** **波函数坍缩 (Wave Function Collapse, WFC)** 算法。基于规则（Constraint-based）生成复杂的地下城、废墟与建筑群，保证所有房间和走廊逻辑连通，绝无死路。
    * **生态分布:** 基于高度、坡度、湿度图，自动生成植被生物群落 (Biomes)。
* **奇点优势:**
    * **One Seed, One World:** 仅需一个 `int seed`，即可在运行时 0 秒加载出一个几百平方公里的复杂开放世界。
    * **无限扩展:** 支持运行时动态生成新的区块 (Chunks)。

---

## 📜 终极数据结构 (The God Struct v3.0)

七大系统的数据交汇点，C++ 核心的灵魂容器：

```cpp
// Singularity_Core/Include/SingularityContext.h

struct alignas(64) SingularityContext {
    // --- 🩸 I. Memory (Linear) ---
    void* memory_arena_base;
    void* frame_stack_ptr;

    // --- 🧠 II. Logic (Fixed64) ---
    uint64_t current_tick;
    void* snapshot_history_buffer;

    // --- 💪 III. Physics (SoA/SIMD) ---
    float* pos_x; float* pos_y; float* pos_z;
    float* vel_x; float* vel_y; float* vel_z;
    uint8_t* collision_layer_mask;

    // --- 💃 IV. Animation (Inertialization) ---
    float* bone_transforms_stream;
    float* bone_velocities_stream;

    // --- 👁️ V. Rendering (GPU Pointers) ---
    void* gpu_instance_data_ptr;   // 映射显存
    uint32_t* indirect_args_ptr;   // 绘制指令

    // --- 🕸️ VI. Frame Graph (Dependency) ---
    uint64_t* pass_dependency_dag;
    void* resource_barrier_stream;

    // --- 🌍 VII. Genesis (PCG World) ---
    int32_t world_seed;            // 世界种子
    void* terrain_heightmap_ptr;   // 地形高度图指针
    void* dungeon_wfc_state;       // 波函数坍缩状态机
    uint32_t active_chunk_count;   // 当前活跃区块数
};