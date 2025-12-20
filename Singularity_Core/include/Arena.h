#pragma once
#include <cstdint>

// ÄÚ´æ¶ÔÆë (64×Ö½Ú)
constexpr size_t ALIGNMENT = 64;

struct Arena {
    uint8_t* Buffer;
    size_t TotalSize;
    uint8_t* Head;
    uint8_t* Tail;

    void Init(void* memory, size_t size) {
        Buffer = (uint8_t*)memory;
        TotalSize = size;
        Head = Buffer;
        Tail = Buffer + TotalSize;
    }

    void* AllocLeft(size_t size) {
        uintptr_t current = (uintptr_t)Head;
        uintptr_t aligned = (current + (ALIGNMENT - 1)) & ~(ALIGNMENT - 1);
        uint8_t* nextHead = (uint8_t*)aligned + size;
        if (nextHead > Tail) return nullptr;
        Head = nextHead;
        return (void*)aligned;
    }

    void* AllocRight(size_t size) {
        uintptr_t current = (uintptr_t)Tail - size;
        uintptr_t aligned = current & ~(ALIGNMENT - 1);
        uint8_t* nextTail = (uint8_t*)aligned;
        if (nextTail < Head) return nullptr;
        Tail = nextTail;
        return (void*)nextTail;
    }

    void ResetRight() {
        Tail = Buffer + TotalSize;
    }
};