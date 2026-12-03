# RetroPLC for OneWare Studio

RetroPLC lays the groundwork for developing IEC 61131-3 Structured Text PLC applications in OneWare Studio. The firmware backend targets the Arduino Opta M7 (`arduino_opta/stm32h747xx/m7`), the only supported hardware target.

| Component | Responsibility |
| --- | --- |
| RetroPLC_OneWareStudioExtension (this repository) | Native IDE integration and stdio language-server adapter |
| OneWare.NodeJS | Shared JavaScript runtime distribution |
| OneWare.STruCpp | Shared Structured Text compiler and language-server distribution |
| [RetroPLC_BuildEnvironment](https://github.com/pcbpat/RetroPLC_BuildEnvironment) | Pinned Git submodule with West commands and a separate Pixi firmware toolchain |
| [RetroPLC_Runtime](https://github.com/pcbpat/RetroPLC_Runtime) | Embedded Zephyr PLC runtime provisioned by West |

## Development setup

The firmware provisioning workspace targets Linux x86-64. Use Git, Pixi, the .NET 10 SDK, Rider, and a compatible local OneWare Studio development build.

1. Register the NodeJS and STruCpp package manifests with OneWare so Extension Manager can discover the dependencies. [NodeJS package source](https://raw.githubusercontent.com/pcbpat/OneWare.NodeJS/main/nodejs.json), [STruCpp package source](https://raw.githubusercontent.com/pcbpat/OneWare.STruCpp/main/strucpp.json)
2. Install NodeJS and then STruCpp through Extension Manager. RetroPLC declares NodeJS 22.0.0 or later and STruCpp 0.8.1 or later.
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

## BuildEnvironment and language-server commands

Pass both absolute external tool paths to each West invocation. `STRUCPP_HOME` is the directory containing the npm manifests and `node_modules`.

```bash
NATIVE_TOOLS="/absolute/path/to/OneWare/Packages/NativeTools"
NODE_EXECUTABLE="$(find "$NATIVE_TOOLS/NodeJS" -type f -name node -print -quit)"
STRUCPP_HOME="$NATIVE_TOOLS/STruCpp"

NODE_EXECUTABLE="$NODE_EXECUTABLE" STRUCPP_HOME="$STRUCPP_HOME" \
  pixi run --manifest-path BuildEnvironment/pixi.toml --locked west plc-transpile /path/to/PLCProject

NODE_EXECUTABLE="$NODE_EXECUTABLE" STRUCPP_HOME="$STRUCPP_HOME" \
  pixi run --manifest-path BuildEnvironment/pixi.toml --locked west plc-build /path/to/PLCProject

STRUCPP_HOME="$STRUCPP_HOME" "$NODE_EXECUTABLE" LanguageServer/language-server.mjs
```

Use a PLC project path without spaces for firmware compilation. The bundled adapter can also be launched from the extension output directory with the same environment setting.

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

### NativeTool discovery

RetroPLC discovers both tools under OneWare's NativeTools directory. NodeJS is resolved recursively under `NodeJS`. STruCpp defaults to `STruCpp` when the setting is empty. If you previously selected a repository-local copy, clear **Settings → Languages → Structured Text → STruCpp installation directory** to switch to the installed package.

An optional absolute custom STruCpp directory takes priority. RetroPLC checks the npm manifests and both the compiler and language-server entry points. An invalid custom path shows an Output warning and blocks activation until corrected or cleared. Reopen the document after fixing a missing dependency. Restart Studio after changing the installation used by an active language server.

RetroPLC supplies `NODE_EXECUTABLE` and `STRUCPP_HOME` to its language-server child process. The IDE launch needs neither variable. Standalone West and adapter commands use the explicit process environment shown above.

## Structured Text editing

Open a standalone `.st` file to use Structured Text highlighting, block indentation on Enter, line comments, and OneWare's bracket matching. The grammar is embedded in the plugin assembly as an Avalonia resource. Build and publish outputs carry the launcher and adapter alongside the plugin.

OneWare starts the STruCpp language server when the editor first needs it. The launcher runs on Linux and macOS, with integration verified on Linux. If a dependency is missing, OneWare reports the problem in Output and keeps syntax highlighting available.

STruCpp supplies completion, hover, navigation and diagnostics through OneWare's native language client. Symbol rename remains disabled because STruCpp 0.8.1 can replace a full variable declaration.

The STruCpp 0.8.1 browser server has no filesystem access. For a native PLC project, the adapter uses the workspace root sent by OneWare and the installed `strucpp/node` source-discovery API to register saved Structured Text sources under `ProjectFiles`, including unopened files. It excludes the top-level `Tests` tree from disk discovery. Explorer and editor tabs remain owned by OneWare.

Each project has its own language-server workspace. Open editor text takes priority over disk, and closing an editor restores the saved version for cross-file analysis. The adapter reconciles disk changes in batches and refreshes diagnostics for open editors after source changes settle. Problems shows diagnostics for open editors. The standalone West compiler can report errors throughout the project, including files whose editors are closed.

Standalone editors retain open-document behavior. The official npm distribution, existing NativeTools and native launch settings remain in use. No VSIX or manual dependency environment configuration is needed in OneWare.

Native PLC project management and Structured Text editing are implemented. The standalone firmware build backend is available through West. IDE firmware actions, device communication and online monitoring are planned. The saved device settings are metadata for future integration.
