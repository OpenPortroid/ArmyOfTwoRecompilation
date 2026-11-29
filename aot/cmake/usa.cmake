set(AO2_USA_ASSETS "${CMAKE_CURRENT_SOURCE_DIR}/assets-usa" CACHE PATH
    "Directory with the USA default.xex and its Title Update 2 default.xexp")
foreach(file IN ITEMS default.xex default.xexp)
    if(NOT EXISTS "${AO2_USA_ASSETS}/${file}")
        message(FATAL_ERROR "Missing ${AO2_USA_ASSETS}/${file}. See aot/assets/README.md.")
    endif()
endforeach()
file(SHA1 "${AO2_USA_ASSETS}/default.xex" disc_sha1)
file(SHA1 "${AO2_USA_ASSETS}/default.xexp" update_sha1)
if(NOT disc_sha1 STREQUAL "0228895185eb2f1750c4b729f6cb73c36e82816a" OR
   NOT update_sha1 STREQUAL "6835aeb44196ea2d5b4a85115f3431fbb13c9ecc")
    message(FATAL_ERROR "Expected the USA disc and its matching Title Update 2 in ${AO2_USA_ASSETS}")
endif()

# Keep both the manifest and the emitted sources inside this build directory.
# The USA TU2 uses the same function addresses and hooks as the EU TU2.
set(AO2_CODEGEN_DIR "${CMAKE_CURRENT_BINARY_DIR}/generated")
set(AO2_CODEGEN_MANIFEST "${CMAKE_CURRENT_BINARY_DIR}/armyoftworecomp_manifest.toml")
set(manifest "${CMAKE_CURRENT_SOURCE_DIR}/armyoftworecomp_manifest.toml")
set_property(DIRECTORY APPEND PROPERTY CMAKE_CONFIGURE_DEPENDS "${manifest}")
file(READ "${manifest}" manifest_text)
string(REPLACE "game_root = \"assets\"" "game_root = \"${AO2_USA_ASSETS}\"" manifest_text "${manifest_text}")
string(REPLACE "assets/default.xex" "${AO2_USA_ASSETS}/default.xex" manifest_text "${manifest_text}")
string(REPLACE "generated/default" "generated" manifest_text "${manifest_text}")
foreach(config IN ITEMS default_functions.toml midasm_hooks.toml)
    string(REPLACE "\"${config}\"" "\"${CMAKE_CURRENT_SOURCE_DIR}/${config}\"" manifest_text "${manifest_text}")
endforeach()
# ReXGlue restamps the manifest with LF. Match it so its input fingerprint
# stays stable between the configure-time generation and the Ninja build.
file(CONFIGURE OUTPUT "${AO2_CODEGEN_MANIFEST}" CONTENT "${manifest_text}" @ONLY NEWLINE_STYLE UNIX)

# CMake needs the list of generated translation units on its first configure.
if(NOT EXISTS "${AO2_CODEGEN_DIR}/sources.cmake")
    execute_process(
        COMMAND "${CMAKE_CURRENT_SOURCE_DIR}/rexglue/${REXSDK_PLATFORM}/bin/rexglue${CMAKE_EXECUTABLE_SUFFIX}"
                codegen "${AO2_CODEGEN_MANIFEST}"
        WORKING_DIRECTORY "${CMAKE_CURRENT_SOURCE_DIR}"
        COMMAND_ERROR_IS_FATAL ANY)
endif()
