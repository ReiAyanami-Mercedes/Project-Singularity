cmake_minimum_required(VERSION 3.10)
project(Singularity_Core)

# 1. 开启 Windows DLL 导出
set(CMAKE_WINDOWS_EXPORT_ALL_SYMBOLS ON)

# =========================================================
# ☢️ 路径修正：从 src 出发，往上跳两级找 Singularity_Host
# =========================================================
# 你的结构：
# Root
#  |- Singularity_Core
#      |- src (我们在哪)
#  |- Singularity_Host (真正的 Unity 项目)

set(UNITY_PLUGIN_DIR "${CMAKE_CURRENT_SOURCE_DIR}/../../Singularity_Host/Assets/Plugins")

# 2. 抓取文件 (src 下的 cpp，和同级的 include)
file(GLOB SOURCES "*.cpp") 
file(GLOB HEADERS "*.h" "include/*.h") # 你的 include 就在 src 旁边

# 3. 包含路径
include_directories("." "include")

# 4. 生成 DLL
add_library(Singularity_Core SHARED ${SOURCES} ${HEADERS})

# 5. 打印路径确认一下 (编译时看输出窗口)
message(STATUS "🎯 Target Unity Dir: ${UNITY_PLUGIN_DIR}")

# 6. 强制核能搬运
add_custom_command(TARGET Singularity_Core POST_BUILD
    COMMAND ${CMAKE_COMMAND} -E make_directory "${UNITY_PLUGIN_DIR}"
    COMMAND ${CMAKE_COMMAND} -E copy_if_different 
        $<TARGET_FILE:Singularity_Core> 
        "${UNITY_PLUGIN_DIR}/Singularity_Core.dll"
    COMMENT "🚀 Deploying DLL to Singularity_Host..."
)