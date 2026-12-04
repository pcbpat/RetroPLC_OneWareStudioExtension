# RetroPLC for OneWare Studio

RetroPLC lays the groundwork for developing IEC 61131-3 Structured Text PLC applications in OneWare Studio. The firmware backend targets the Arduino Opta M7 (`arduino_opta/stm32h747xx/m7`), the only supported hardware target.

| Component | Responsibility |
| --- | --- |
| OneWare Studio | Unmodified IDE host |
| OneWare.NodeJS | Shared Node.js runtime |
| OneWare.STruCpp | Native language server and Structured Text compiler |
| OneWare.StructuredText | Structured Text editor and LSP integration |
| RetroPLC | Native PLC projects and engineering functionality |
| [RetroPLC_BuildEnvironment](https://github.com/pcbpat/RetroPLC_BuildEnvironment) | Pinned Git submodule with West commands and a separate Pixi firmware toolchain |
| [RetroPLC_Runtime](https://github.com/pcbpat/RetroPLC_Runtime) | Embedded Zephyr PLC runtime provisioned by West |

## Development setup

The firmware provisioning workspace targets Linux x86-64. Use Git, Pixi, the .NET 10 SDK, Rider, and a compatible local OneWare Studio development build.

1. Register all three shared package manifests in Extension Manager. [NodeJS](https://raw.githubusercontent.com/pcbpat/OneWare.NodeJS/main/oneware-extension.json), [STruCpp](https://raw.githubusercontent.com/pcbpat/OneWare.STruCpp/main/oneware-extension.json), [StructuredText](https://raw.githubusercontent.com/pcbpat/OneWare.StructuredText/main/oneware-extension.json)
2. Install OneWare.StructuredText and its dependencies through Extension Manager. RetroPLC requires OneWare.StructuredText 0.1.0, NodeJS 22.0.0, and STruCpp 0.8.1.1 or later.
3. Clone RetroPLC and initialize its pinned submodule with `git submodule update --init --recursive`.
4. Run `pixi run setup` from the repository root when the firmware toolchain is needed. It delegates to BuildEnvironment's own Pixi workspace.
5. Build the solution in Rider or run `dotnet build OneWare.RetroPLC.slnx`.
6. Launch OneWare with the locally built module using the Rider settings below.

## PLC projects

Use **File → New → PLC Project** or the Welcome screen to create a Structured Text PLC Project. Choose a name and an existing destination directory. **Create new Folder** adds a named directory under the selected location. OneWare opens `Main.st` and makes the created project active. Use **File → Open → PLC Project** to reopen a `.plcproj` file.

The `.plcproj` file uses native OneWare JSON project properties. In Project Explorer, the root menu offers **Save**, **Reload**, **Project Settings**, and **Edit** for the project file. The physical `ProjectFiles` folder contains:

```text
ProjectFiles/
├── DataTypes/
│   ├── Aliases and Subranges/
│   ├── Arrays/
│   ├── Enumerations/
│   └── Structures/
├── POUs/
│   ├── Function Blocks/
│   ├── Functions/
│   └── Programs/Main.st
├── Interfaces/
├── Configurations/Configuration1.st
└── Tests/
```

Project Settings stores the hardware target and device connection metadata. The starter selects Arduino Opta M7, serial transport, 115200 baud, UDP port 1337, and a 10000 ms timeout. The serial port and UDP host can remain blank. Arduino Opta is the only supported target. The firmware backend currently fixes its build target independently of the project setting.

OneWare excludes `Build` and `.git` from the generated project's Explorer tree. The standalone West backend scans `ProjectFiles` recursively and omits the top-level `Tests` subtree. It creates `Build/Generated` and `Build/Zephyr` when needed. The native project metadata has no effect on that scan.

The project system uses the host's OneWare.Essentials, OneWare.ProjectSystem and OneWare.Settings assemblies. Build references use the published 1.0.47 SDK packages.

## Standalone BuildEnvironment commands

Pass both absolute external tool paths to each West invocation. `STRUCPP_HOME` is the directory containing the npm manifests and `node_modules`.

```bash
NATIVE_TOOLS="/absolute/path/to/OneWare/Packages/NativeTools"
NODE_EXECUTABLE="$(find "$NATIVE_TOOLS/NodeJS" -type f -name node -print -quit)"
STRUCPP_HOME="$NATIVE_TOOLS/STruCpp"

NODE_EXECUTABLE="$NODE_EXECUTABLE" STRUCPP_HOME="$STRUCPP_HOME" \
  pixi run --manifest-path BuildEnvironment/pixi.toml --locked west plc-transpile /path/to/PLCProject

NODE_EXECUTABLE="$NODE_EXECUTABLE" STRUCPP_HOME="$STRUCPP_HOME" \
  pixi run --manifest-path BuildEnvironment/pixi.toml --locked west plc-build /path/to/PLCProject
```

Use a PLC project path without spaces for firmware compilation.

## Rider development

Open `OneWare.RetroPLC.slnx` and use the local run configuration:

| Setting | Value |
| --- | --- |
| Configuration type | .NET Executable |
| Executable | Local OneWare Studio development build |
| Arguments | `--modules "$PROJECT_DIR$/src/OneWare.RetroPLC/bin/Debug/net10.0"` |
| Working directory | `$PROJECT_DIR$/src/OneWare.RetroPLC/bin/Debug/net10.0` |
| Host environment | Keep `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=0` if required by the local OneWare development build |
| Before launch | Build extension project |

Use an absolute module directory if entering the arguments outside Rider. The globalization setting addresses a loader issue in the local OneWare development build. RetroPLC works as an independent extension through native OneWare APIs and requires no changes to upstream OneWare or its binaries.

For local development, load RetroPLC with `--modules` and let Studio load the installed StructuredText plugin. The RetroPLC package source is optional when using a local build. Its remote compatibility metadata becomes available when a release is published.

## Structured Text editing

OneWare.StructuredText provides highlighting, indentation, folding, line comments, completion, hover, diagnostics, and navigation through the native STruCpp language server. Symbol rename is currently disabled by OneWare.StructuredText because of the upstream declaration-range issue.

The native server resolves unopened workspace sources. With the tested versions, it also discovered ordinary Structured Text sources in `Tests` and nested PLC projects. The editor's source scope can therefore differ from the standalone West build's. Dependent diagnostics did not refresh automatically during the tested Studio disk changes. Explicit watched-file notifications refreshed them in a direct protocol test.

RetroPLC keeps compiler-only locators for the installed NodeJS and STruCpp NativeTools for future build actions. The IDE launch needs no compiler environment variables. Set the tool paths explicitly only when invoking standalone West.

Native PLC project management and Structured Text editing are available. The standalone firmware build backend runs through West. IDE firmware actions, device communication, and online monitoring are planned. Device settings are persistent metadata for that future integration.
