# 🚀 开发日志：奇点引擎 (Singularity Engine) - 构建混合渲染管线与风格化着色

**日期:** 2025-12-20
**主题:** 宿主-设备架构 (Host-Device), URP HLSL, GPU Instancing, NPR 风格化渲染
**状态:** ✅ 视觉原型已完成 (Visual Prototype Complete)

---

## 📅 概览 (Overview)

今天是 **奇点引擎 (Singularity Engine)** 的一个重要里程碑。我们成功搭建了 **"宿主-设备 (Host-Device)"** 架构，正式摆脱了对 Unity 传统 GameObject 的依赖，转向了高性能的、数据驱动的渲染管线。

我们从最初的“粉色方块报错噩梦”，成功通过 **GPU Instancing** 渲染出了 10,000+ 个实体，并为其赋予了独特的 **“绝区零 (ZZZ)”** 风格化视觉效果。

---

## 🏗️ 架构：宿主-设备模式 (Host-Device Pattern)

为了追求极致性能，我们没有使用 Unity 沉重的 `Transform` 组件，而是将逻辑解耦为两层：

1.  **宿主 Host (Unity/C#):** 充当窗口管理器和资源分配器。它负责管理 `ComputeBuffer` 并处理与原生插件的桥接。
2.  **设备 Device (C++ DLL & GPU):**
    * **C++ 核心:** 成功加载了 `Singularity_Core.dll`。验证了内存地址的链接。
    * **GPU:** 直接从显存 (VRAM) 中的 `StructuredBuffer` 读取数据并渲染实体。

> **核心成就:** C++ 核心已成功激活并连接。Bridge 脚本成功将数据指针传递给 GPU，且没有产生 GC 开销。

---

## 🎨 渲染管线：URP 原生 HLSL

今天最大的挑战是将我们的自定义 Shader 迁移到 **URP (Universal Render Pipeline)**。标准的 `CGPROGRAM` 和 `.cginc` 引用导致了严重的兼容性问题（经典的“粉色方块”）。

我们使用符合 SRP Batcher 标准的 **纯 HLSL** 重写了 Shader。

### 关键技术实现：

1.  **过程化 Instancing 设置 (Procedural Instancing Setup):**
    我们在顶点着色器中通过手动构建 `unity_ObjectToWorld` 矩阵，绕过了 Unity 标准的 Transform 变换管线。

    ```hlsl
    void setup()
    {
        #ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
            uint id = unity_InstanceID;
            RenderData data = _RenderBuffer[id];

            // 手动构建矩阵 (位置 + 缩放)
            unity_ObjectToWorld._11_21_31_41 = float4(data.scale.x, 0, 0, 0);
            unity_ObjectToWorld._12_22_32_42 = float4(0, data.scale.y, 0, 0);
            unity_ObjectToWorld._13_23_33_43 = float4(0, 0, data.scale.z, 0);
            unity_ObjectToWorld._14_24_34_44 = float4(data.position.x, data.position.y, data.position.z, 1);
            // ... 逆矩阵计算 ...
        #endif
    }
    ```

2.  **URP 核心库:**
    切换到了 `Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl` 和 `Lighting.hlsl`，以支持原生的 URP 光照 (`GetMainLight()`)。

---

## 🖌️ 美术风格："绝区零"式混合 NPR (Hybrid NPR)

为了实现类似 **《绝区零 (ZZZ)》** 的美学风格，我们在片元着色器中直接实现了一套 **卡通渲染 + PBR** 的混合管线。

### 配方如下：
* **硬阴影 (Hard Shadows):** 使用 `smoothstep` 对 `NdotL` 进行处理，创造出锐利、动漫感的明暗交界线。
* **风格化高光 (Stylized Specular):** 收紧 Blinn-Phong 高光范围，使其看起来像抛光的金属或塑料。
* **赛博边缘光 (Cyber Rim Light):** 添加高强度的 Fresnel 边缘光，强调轮廓并增加“赛博朋克”的科技感。

![Visual Result]![alt text](Ocean.png)
*(10,000 个方块使用 ZZZ 风格 Shader 渲染的效果)*

---

## 🐛 排坑记录 (Bug Hunting)

### 1. "幽灵组件" (The Ghost Component)
* **现象:** 代码逻辑正确，但持续报 `NullReferenceException`。
* **原因:** 物体上挂载了两个脚本组件（一个配置正确，一个为空）。空组件在循环中崩溃。
* **修复:** 清理 Inspector 面板，确保单例逻辑。

### 2. "量子纠缠" (0,0,0 坐标重叠)
* **现象:** 所有 10,000 个方块都重叠渲染在 (0,0,0) 坐标。
* **原因:** 顶点着色器中缺少 `UNITY_SETUP_INSTANCE_ID(v)`。GPU 无法获取正确的 Instance ID，默认读取索引 0。
* **修复:** 在 HLSL 结构体中正确初始化并激活了 Instance ID。

### 3. URP 兼容性问题
* **现象:** Shader 编译错误 (`Parse error at line 9`)。
* **原因:** `[Header]` 标签中含有隐藏字符，且在 URP 项目中混用了 Built-in 的语法。
* **修复:** 重写为严格的 HLSL 语法，并移除了装饰性字符。

---

## 🔮 下一步计划 (Next Steps)

目前的运动仍然是由简单的 C# 正弦波 (`Mathf.Sin`) 驱动的。现在的管线虽然画面就绪，但处于“无脑”状态。

**明日目标 (阶段二):**
1.  **切断 C# 控制:** 停止在 C# 中计算位置。
2.  **连接大脑:** 在 C++ 中实现物理循环。
3.  **数据流:** 使用 `memcpy` 将 C++ 计算出的位置直接流式传输到 GPU 的 `ComputeBuffer`。
4.  **算法:** 实现基础的 **Boids (群聚算法)** 或 **空间哈希 (Spatial Hashing)**，赋予粒子“生命”。

---

*Singularity Engine 开发日志 - 报告结束*