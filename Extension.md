# RetroPLC

RetroPLC is an IEC 61131-3 Structured Text development environment for OneWare Studio. The initial firmware target is the Arduino Opta M7. STruCpp provides the compiler and language server, and RetroPLC BuildEnvironment uses West and Zephyr to build firmware with the RetroPLC Runtime.

Phase 1 provides the native extension module, a NodeJS NativeTool locator, a shared STruCpp 0.8.1 installation, and a bundled LSP stdio adapter. PLC project management, language-service integration, firmware actions, and MCUmgr/SMP deployment and monitoring are planned.

For development, install the OneWare NodeJS NativeTool and use the root `pixi run setup` task to provision STruCpp and the pinned BuildEnvironment submodule. For Structured Text editing, select the provisioned `STruCpp` directory in **Settings → Languages → Structured Text** or leave the setting empty to use OneWare’s `NativeTools/STruCpp` directory. Standalone West commands use the absolute `NODE_EXECUTABLE` and `STRUCPP_HOME` paths. See the [repository README](https://github.com/pcbpat/RetroPLC_OneWareStudioExtension#readme) for prerequisites and the Rider build and debug configuration.
