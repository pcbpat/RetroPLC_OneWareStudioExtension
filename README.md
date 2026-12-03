# RetroPLC for OneWare Studio

RetroPLC lays the groundwork for developing IEC 61131-3 Structured Text PLC applications in OneWare Studio. The firmware backend targets the Arduino Opta M7 (`arduino_opta/stm32h747xx/m7`), the only supported hardware target.

| Component | Role |
| --- | --- |
| RetroPLC extension (this repository) | Native OneWare module, shared STruCpp npm installation, and stdio language-server adapter |
| [RetroPLC_BuildEnvironment](https://github.com/pcbpat/RetroPLC_BuildEnvironment) | Pinned Git submodule with West commands and a separate Pixi firmware toolchain |
| [RetroPLC_Runtime](https://github.com/pcbpat/RetroPLC_Runtime) | Zephyr PLC runtime provisioned by West in BuildEnvironment |
| [OneWare.NodeJS](https://github.com/pcbpat/OneWare.NodeJS) | Shared NodeJS NativeTool managed by OneWare Studio |

STruCpp 0.8.1 supplies the compiler API used by West and the browser-worker language server bridged to LSP stdio by the extension adapter. Zephyr and West provide the runtime and firmware build. MCUmgr/SMP is the planned IDE transport for deployment and online monitoring.

## Development setup

The provisioning workspace targets Linux x86-64. Install Git, Pixi, the .NET 10 SDK, Rider, and a compatible local OneWare Studio development build. Install the NodeJS NativeTool using OneWare Studio before provisioning. The extension resolves Node through OneWare's `IPaths.NativeToolsDirectory`. The development task searches under `~/OneWareStudio/Packages/NativeTools/NodeJS` by default. Both searches assume one installed distribution. With multiple executable candidates, enumeration order is unspecified.

From the repository root, run:

```bash
pixi run setup
```

This initializes the pinned BuildEnvironment submodule, runs its setup with its own Pixi manifest and lockfile, and provisions `STruCpp/node_modules` using the NativeTool's npm CLI and `npm ci --omit=dev`. To provision only STruCpp or use a custom OneWare NativeTools location:

```bash
NODE_EXECUTABLE="/absolute/path/to/Node Tools/bin/node" pixi run setup-strucpp
```

## BuildEnvironment and language-server commands

Pass both absolute external tool paths to each West invocation. `STRUCPP_HOME` is the directory containing the npm manifests and `node_modules`.

```bash
NODE_EXECUTABLE="/absolute/path/to/Node Tools/bin/node"
STRUCPP_HOME="$PWD/STruCpp"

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
| Arguments | `--modules .` |
| Working directory | `src/OneWare.RetroPLC/bin/Debug/net10.0` |
| Before launch | Build extension project |

The extension's build produces the plugin DLL, `compatibility.txt`, and the linked `LanguageServer/language-server.mjs` adapter. Publish output also includes the adapter. STruCpp, Node.js, and the firmware workspace are provisioned separately.

## Implementation status

Phase 1 provides the native module entry point, Node locator, shared compiler provisioning, and standalone language-server adapter. PLC project creation and settings, IDE language registration, editor integration, build and deployment actions, and online monitoring are planned.
