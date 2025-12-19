cmake_minimum_required(VERSION 3.15)

# 项目名称：奇点核心
project(Singularity_Core LANGUAGES CXX)

# 强制使用 C++20 (为了 Concept 和更好的模板支持)
set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

# --------------------------------------------------------
# 1. 搜集源码
# --------------------------------------------------------
file(GLOB_RECURSE SRC_FILES "Singularity_Core/src/*.cpp")
file(GLOB_RECURSE HDR_FILES "Singularity_Core/include/*.h")

# --------------------------------------------------------
# 2. 生成动态库 (DLL)
# --------------------------------------------------------
add_library(${PROJECT_NAME} SHARED ${SRC_FILES} ${HDR_FILES})

# 包含头文件路径
target_include_directories(${PROJECT_NAME} PUBLIC 
    $<BUILD_INTERFACE:${CMAKE_CURRENT_SOURCE_DIR}/Singularity_Core/include>
)

# --------------------------------------------------------
# 3. 自动化部署 (The Pipeline)
# --------------------------------------------------------
# 定义 Unity 的 Plugins 目录位置
set(UNITY_PLUGIN_DIR "${CMAKE_SOURCE_DIR}/Singularity_Host/Assets/Plugins")

# 编译后自动拷贝 DLL
add_custom_command(TARGET ${PROJECT_NAME} POST_BUILD
    COMMAND ${CMAKE_COMMAND} -E make_directory "${UNITY_PLUGIN_DIR}"
    COMMAND ${CMAKE_COMMAND} -E copy_if_different "$<TARGET_FILE:${PROJECT_NAME}>" "${UNITY_PLUGIN_DIR}/"
    COMMENT "☢️  [SINGULARITY] Deploying Core DLL to Unity Host..."
)