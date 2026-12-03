# RetroPLC

RetroPLC provides IEC 61131-3 Structured Text editing in OneWare Studio. STruCpp supplies the language server and compiler. The firmware toolchain uses West and Zephyr to build the RetroPLC Runtime for the Arduino Opta M7. Create and open native `.plcproj` projects from OneWare's File menu or Welcome screen. New projects include a Structured Text starter program and task configuration under the physical `ProjectFiles` folder. Project Settings persists the Arduino Opta target and serial or UDP connection details.

Structured Text editing and native project management are available now. Project editors resolve symbols from unopened Structured Text sources under `ProjectFiles` and refresh open-editor diagnostics after related files change. Firmware builds run through the standalone West backend. IDE firmware actions, device connections, and online monitoring are planned.

Register the package manifests with OneWare, then install NodeJS and STruCpp through Extension Manager. RetroPLC discovers both installed NativeTools automatically. [NodeJS package source](https://raw.githubusercontent.com/pcbpat/OneWare.NodeJS/main/nodejs.json), [STruCpp package source](https://raw.githubusercontent.com/pcbpat/OneWare.STruCpp/main/strucpp.json)

For development, build the plugin in Rider or with .NET 10 and launch OneWare with the built module. Use `pixi run setup` when the firmware toolchain is needed. See the [repository README](https://github.com/pcbpat/RetroPLC_OneWareStudioExtension#readme) for Rider configuration and standalone West commands.
