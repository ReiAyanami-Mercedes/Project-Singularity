#include "Singularity_Core.h"
#include <windows.h>

using namespace Singularity;

extern "C" {
    SINGULARITY_API SingularityContext* Singularity_Init(unsigned long long memorySize) {
        void* raw_memory = VirtualAlloc(NULL, memorySize, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
        if (!raw_memory) return nullptr;

        SingularityContext* ctx = (SingularityContext*)raw_memory;
        size_t offset = (sizeof(SingularityContext) + 63) & ~63;
        ctx->WorldArena.Init((uint8_t*)raw_memory + offset, memorySize - offset);

        void* ecsBuffer = ctx->WorldArena.AllocLeft(sizeof(RigidBodyComponent) * MAX_ENTITIES);
        ctx->WorldRegistry.Init(ecsBuffer);

        ctx->HandshakeCode = 2077;
        return ctx;
    }

    SINGULARITY_API void Singularity_UpdatePhysics(SingularityContext* ctx, float dt) {
        if (!ctx) return;
        Fixed64 fixedDt(dt);
        uint32_t count = ctx->WorldRegistry.EntityCount;
        RigidBodyComponent* bodies = ctx->WorldRegistry.RigidBodies;

        // 边界定义：-10 到 10 的盒子
        Fixed64 boundary(10.0f);

        // 1. 移动与边界碰撞
        for (uint32_t i = 0; i < count; ++i) {
            bodies[i].Position = bodies[i].Position + (bodies[i].Velocity * fixedDt);

            // X 轴边界反弹
            if (bodies[i].Position.x > boundary) { bodies[i].Velocity.x = -bodies[i].Velocity.x; bodies[i].Position.x = boundary; }
            if (bodies[i].Position.x < -boundary) { bodies[i].Velocity.x = -bodies[i].Velocity.x; bodies[i].Position.x = -boundary; }
            // Z 轴边界反弹
            if (bodies[i].Position.z > boundary) { bodies[i].Velocity.z = -bodies[i].Velocity.z; bodies[i].Position.z = boundary; }
            if (bodies[i].Position.z < -boundary) { bodies[i].Velocity.z = -bodies[i].Velocity.z; bodies[i].Position.z = -boundary; }
        }

        // 2. 实体间碰撞 (Brutal O(N^2))
        for (uint32_t i = 0; i < count; ++i) {
            for (uint32_t j = i + 1; j < count; ++j) {
                FixedVec3 diff = bodies[i].Position - bodies[j].Position;
                Fixed64 distSq = diff.LengthSquared();
                Fixed64 combinedRadius = bodies[i].Radius + bodies[j].Radius;
                Fixed64 radiusSq = combinedRadius * combinedRadius;

                if (distSq < radiusSq) {
                    // 发生碰撞：简单交换速度（模拟完全弹性碰撞）
                    FixedVec3 temp = bodies[i].Velocity;
                    bodies[i].Velocity = bodies[j].Velocity;
                    bodies[j].Velocity = temp;

                    // 简单的位置修正防止重叠
                    bodies[i].Position = bodies[i].Position + (bodies[i].Velocity * fixedDt);
                }
            }
        }
    }

    SINGULARITY_API uint32_t Singularity_CreateEntity(SingularityContext* ctx, float px, float py, float pz, float vx, float vy, float vz) {
        if (!ctx) return 0xFFFFFFFF;
        return ctx->WorldRegistry.CreateEntity(FixedVec3(px, py, pz), FixedVec3(vx, vy, vz), Fixed64(0.5f));
    }

    SINGULARITY_API void Singularity_Shutdown(SingularityContext* ctx) {
        if (ctx) VirtualFree(ctx, 0, MEM_RELEASE);
    }
}