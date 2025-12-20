#pragma once
#include <cstdint>

namespace Singularity {
    struct Fixed64 {
        int64_t RawValue;
        static constexpr int64_t FRACTIONAL_BITS = 16;
        static constexpr int64_t SCALE = 1LL << FRACTIONAL_BITS;

        Fixed64() : RawValue(0) {}
        explicit Fixed64(int32_t v) : RawValue((int64_t)v << FRACTIONAL_BITS) {}
        explicit Fixed64(float v) : RawValue((int64_t)(v* (float)SCALE)) {}

        static Fixed64 FromRaw(int64_t raw) {
            Fixed64 f; f.RawValue = raw; return f;
        }

        Fixed64 operator+(const Fixed64& other) const { return FromRaw(RawValue + other.RawValue); }
        Fixed64 operator-(const Fixed64& other) const { return FromRaw(RawValue - other.RawValue); }
        Fixed64 operator*(const Fixed64& other) const {
            return FromRaw((RawValue * other.RawValue) >> FRACTIONAL_BITS);
        }
        bool operator>(const Fixed64& other) const { return RawValue > other.RawValue; }
        bool operator<(const Fixed64& other) const { return RawValue < other.RawValue; }
        Fixed64 operator-() const { return FromRaw(-RawValue); }
    };

    struct FixedVec3 {
        Fixed64 x, y, z;
        FixedVec3() = default;
        FixedVec3(float fx, float fy, float fz) : x(fx), y(fy), z(fz) {}

        FixedVec3 operator+(const FixedVec3& other) const {
            FixedVec3 res;
            res.x = x + other.x; res.y = y + other.y; res.z = z + other.z;
            return res;
        }
        FixedVec3 operator-(const FixedVec3& other) const {
            FixedVec3 res;
            res.x = x - other.x; res.y = y - other.y; res.z = z - other.z;
            return res;
        }
        FixedVec3 operator*(Fixed64 scalar) const {
            FixedVec3 res;
            res.x = x * scalar; res.y = y * scalar; res.z = z * scalar;
            return res;
        }

        Fixed64 LengthSquared() const {
            return (x * x) + (y * y) + (z * z);
        }
    };
}