cmake_minimum_required(VERSION 3.21)
project(PokerLogViewer NONE)

set(CSPROJ "${CMAKE_SOURCE_DIR}/src/PokerLogViewer.csproj")

add_custom_target(PokerLogViewer ALL
    COMMAND dotnet build "${CSPROJ}" -c Release
    WORKING_DIRECTORY "${CMAKE_SOURCE_DIR}"
    COMMENT "Build PokerLogViewer (WPF)"
)
