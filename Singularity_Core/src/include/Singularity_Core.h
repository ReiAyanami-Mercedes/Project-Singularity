#pragma once
#include "Arena.h"
#include "FixedMath.h"
#include "ECS.h"

#ifdef _WIN32
#define SINGULARITY_API __declspec(dllexport)
#else
#define SINGULARITY_API
#endif

extern "C" {
    // 引擎上下文：现在包含 ECS 注册表
    struct SingularityContext {
        Arena WorldArena;
        Singularity::Registry WorldRegistry;
        int HandshakeCode;
    };

    SINGULARITY_API SingularityContext* Singularity_Init(unsigned long long memorySize);
    SINGULARITY_API void Singularity_Shutdown(SingularityContext* ctx);

    // ECS 系统接口
    SINGULARITY_API void Singularity_UpdatePhysics(SingularityContext* ctx, float dt);
    SINGULARITY_API uint32_t Singularity_CreateEntity(SingularityContext* ctx, float px, float py, float pz, float vx, float vy, float vz);

    // 内存测试接口
    SINGULARITY_API void* Singularity_TestAlloc(SingularityContext* ctx, int size);
    SINGULARITY_API void Singularity_FrameReset(SingularityContext* ctx);
}