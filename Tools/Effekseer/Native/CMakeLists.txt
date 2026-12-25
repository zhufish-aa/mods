cmake_minimum_required(VERSION 3.20)
project(AftertidesFX LANGUAGES CXX)
file(TO_CMAKE_PATH "${SDK}" SDK)
set(CMAKE_MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")
set(CMAKE_CXX_STANDARD 17)
foreach(opt BUILD_EXAMPLES BUILD_TOOLS BUILD_GL BUILD_DX9 BUILD_DX12 NETWORK_ENABLED)
  set(${opt} OFF CACHE BOOL "" FORCE)
endforeach()
add_subdirectory("${SDK}" runtime EXCLUDE_FROM_ALL)

# Keep the pinned checkout pristine. Compile variants in the build tree.
# Source colors stay straight. Accumulate coverage for alpha and preserve it for light.
set(dx "${SDK}/Dev/Cpp/EffekseerRendererDX11/EffekseerRendererDX11")
set(state "${dx}/EffekseerRendererDX11.RenderState.cpp")
string(ASCII 239 187 191 bom)
file(READ "${state}" source)
string(REPLACE "${bom}" "" source "${source}")
# WebGL uses LINEAR_MIPMAP_LINEAR for authored linear samplers. Keep the
# point-filter path and each texture's wrap / mip-chain settings intact.
string(REPLACE "D3D11_FILTER_MIN_MAG_LINEAR_MIP_POINT"
 "initializingEditor ? D3D11_FILTER_MIN_MAG_LINEAR_MIP_POINT : D3D11_FILTER_MIN_MAG_MIP_LINEAR" source "${source}")
string(REPLACE "if (renderer_->GetImpl()->IsPremultipliedAlphaEnabled)" "if (true)" source "${source}")
string(REPLACE "auto alphaBlend = (int32_t)next_.AlphaBlend;"
 "extern thread_local int diagnosticBlend; int alphaBlend = diagnosticBlend < 0 ? (int32_t)next_.AlphaBlend : diagnosticBlend;" source "${source}")
file(CONFIGURE OUTPUT "${CMAKE_CURRENT_BINARY_DIR}/RenderState.cpp" CONTENT "extern thread_local bool initializingEditor;\n@source@" @ONLY)
get_target_property(files EffekseerRendererDX11 SOURCES)
list(REMOVE_ITEM files "${state}")
set_property(TARGET EffekseerRendererDX11 PROPERTY SOURCES "${files};${CMAKE_CURRENT_BINARY_DIR}/RenderState.cpp")
target_include_directories(EffekseerRendererDX11 PRIVATE "${dx}")
add_library(AftertidesFX SHARED Bridge.cpp)
target_compile_definitions(AftertidesFX PRIVATE NOMINMAX WIN32_LEAN_AND_MEAN)
target_compile_options(AftertidesFX PRIVATE /utf-8 /W4 /external:anglebrackets /external:W0 /EHsc)
target_link_libraries(AftertidesFX PRIVATE EffekseerRendererDX11 d3dcompiler dxgi d3d11 ole32)
find_program(FXC fxc.exe HINTS "C:/Program Files (x86)/Windows Kits/10/bin/${CMAKE_VS_WINDOWS_TARGET_PLATFORM_VERSION}/x64" REQUIRED)
# The stock centroid shader reuses a single UV for all covered samples. On
# thin moving meshes this aliases the internal texture even with 4x MSAA.
# Compile from the pinned sources into the build tree. Custom materials and
# screen-space distortion keep the original SDK implementations.
get_target_property(files EffekseerRendererDX11 SOURCES)
foreach(unit ModelRenderer Renderer)
  set(input "${dx}/EffekseerRendererDX11.${unit}.cpp")
  list(REMOVE_ITEM files "${input}")
  file(READ "${input}" source)
  string(REPLACE "${bom}" "" source "${source}")
  # Bind the SDK binaries or the sample-frequency variants once, when the
  # renderer creates its built-in shaders. No per-draw shader substitution.
  foreach(ps Standard_PS Standard_PS_Ad Standard_Lighting_PS Standard_Lighting_PS_Ad
             ShaderPS_ ShaderPS_15_ ShaderLightingPS_ ShaderLightingPS_15_)
    string(REPLACE "sizeof(${ps}::g_main)" "${ps}::codeSize()" source "${source}")
    string(REPLACE "${ps}::g_main" "${ps}::code()" source "${source}")
  endforeach()
  file(CONFIGURE OUTPUT "${CMAKE_CURRENT_BINARY_DIR}/${unit}.cpp"
       CONTENT "extern thread_local bool initializingEditor;\n@source@" @ONLY)
  list(APPEND files "${CMAKE_CURRENT_BINARY_DIR}/${unit}.cpp")
endforeach()
file(MAKE_DIRECTORY "${CMAKE_CURRENT_BINARY_DIR}/ShaderHeader")
file(GLOB shader_inputs "${dx}/Shader/*.fx")
foreach(shader model_unlit_ps model_lit_ps ad_model_unlit_ps ad_model_lit_ps)
  set(header "${CMAKE_CURRENT_BINARY_DIR}/ShaderHeader/${shader}_samples.h")
  file(CONFIGURE OUTPUT "${CMAKE_CURRENT_BINARY_DIR}/ShaderHeader/${shader}.h" CONTENT [=[
#include "@dx@/ShaderHeader/@shader@.h"
static
#include "@shader@_samples.h"
static const BYTE* code() { return initializingEditor ? g_main : g_samples; }
static int codeSize() { return initializingEditor ? sizeof(g_main) : sizeof(g_samples); }
]=] @ONLY)
  add_custom_command(OUTPUT "${header}" COMMAND "${FXC}" /nologo /O3 /Zpc /T ps_5_0 /E main
    /D __INST__=40 /D centroid=sample /Vn g_samples /Fh "${header}" "${dx}/Shader/${shader}.fx"
    DEPENDS ${shader_inputs} VERBATIM)
  list(APPEND generated_shaders "${header}")
endforeach()
add_custom_target(AftertidesSampleShaders DEPENDS ${generated_shaders})
add_dependencies(EffekseerRendererDX11 AftertidesSampleShaders)
set_property(TARGET EffekseerRendererDX11 PROPERTY SOURCES "${files}")
foreach(entry FullScreenVS initialize resolve resolveMS)
  set(profile ps_5_0)
  if(entry STREQUAL FullScreenVS)
    set(profile vs_5_0)
  endif()
  set(output "${CMAKE_CURRENT_BINARY_DIR}/${entry}.h")
  add_custom_command(OUTPUT "${output}" COMMAND "${FXC}" /nologo /O3 /T ${profile} /E ${entry} /Vn ${entry}Code /Fh "${output}" "${CMAKE_CURRENT_SOURCE_DIR}/Composite.hlsl" DEPENDS Composite.hlsl VERBATIM)
  target_sources(AftertidesFX PRIVATE "${output}")
endforeach()
target_include_directories(AftertidesFX PRIVATE "${CMAKE_CURRENT_BINARY_DIR}")
