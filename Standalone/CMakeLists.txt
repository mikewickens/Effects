cmake_minimum_required(VERSION 3.15)
project(JugglerScreensaver C)

set(CMAKE_C_STANDARD 11)

# ─── Source files ──────────────────────────────────────────────────
add_executable(juggler WIN32
    juggler_scr.c
)

# Link D3D11 + DXGI + D3DCompiler
target_link_libraries(juggler PRIVATE
    d3d11
    dxgi
    d3dcompiler
    user32
    gdi32
)

# Enable /O2 in Release
if(MSVC)
    target_compile_options(juggler PRIVATE
        $<$<CONFIG:Release>:/O2 /GL>
    )
    target_link_options(juggler PRIVATE
        $<$<CONFIG:Release>:/LTCG>
    )
    # Silence warnings about secure CRT functions
    target_compile_definitions(juggler PRIVATE _CRT_SECURE_NO_WARNINGS)
endif()

# ─── Post-build: copy shaders next to executable ──────────────────
add_custom_command(TARGET juggler POST_BUILD
    COMMAND ${CMAKE_COMMAND} -E make_directory
        "$<TARGET_FILE_DIR:juggler>/shaders"
    COMMAND ${CMAKE_COMMAND} -E copy_if_different
        "${CMAKE_SOURCE_DIR}/shaders/juggler_vs.hlsl"
        "$<TARGET_FILE_DIR:juggler>/shaders/juggler_vs.hlsl"
    COMMAND ${CMAKE_COMMAND} -E copy_if_different
        "${CMAKE_SOURCE_DIR}/shaders/juggler_ps.hlsl"
        "$<TARGET_FILE_DIR:juggler>/shaders/juggler_ps.hlsl"
    COMMENT "Copying shader files to output directory"
)

# ─── Optional: rename .exe → .scr for screensaver installation ────
add_custom_target(screensaver ALL
    COMMAND ${CMAKE_COMMAND} -E copy_if_different
        "$<TARGET_FILE:juggler>"
        "$<TARGET_FILE_DIR:juggler>/juggler.scr"
    DEPENDS juggler
    COMMENT "Creating juggler.scr from juggler.exe"
)

# ─── Install target (optional) ────────────────────────────────────
install(FILES
    "$<TARGET_FILE_DIR:juggler>/juggler.scr"
    DESTINATION .
)
install(DIRECTORY shaders/ DESTINATION shaders
    FILES_MATCHING PATTERN "*.hlsl"
)
