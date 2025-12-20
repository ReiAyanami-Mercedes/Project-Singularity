#pragma once
#include <cstdint>
#include "FixedMath.h"

namespace Singularity {
    constexpr uint32_t MAX_ENTITIES = 10000;
    using Entity = uint32_t;

    struct RigidBodyComponent {
        FixedVec3 Position;
        FixedVec3 Velocity;
        Fixed64 Radius; // ÐÂÔö£ºÅö×²°ë¾¶
    };

    struct Registry {
        uint32_t EntityCount;
        RigidBodyComponent* RigidBodies;

        void Init(void* memoryBuffer) {
            RigidBodies = (RigidBodyComponent*)memoryBuffer;
            EntityCount = 0;
        }

        Entity CreateEntity(FixedVec3 pos, FixedVec3 vel, Fixed64 radius) {
            if (EntityCount >= MAX_ENTITIES) return 0xFFFFFFFF;
            uint32_t id = EntityCount++;
            RigidBodies[id].Position = pos;
            RigidBodies[id].Velocity = vel;
            RigidBodies[id].Radius = radius;
            return id;
        }
    };
}