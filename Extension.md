# RetroPLC

RetroPLC provides IEC 61131-3 Structured Text editing in OneWare Studio. STruCpp supplies the language server and compiler. The firmware toolchain uses West and Zephyr to build the RetroPLC Runtime for the Arduino Opta M7. PLC project management, IDE firmware actions, and MCUmgr/SMP deployment and monitoring are planned.

Register the package manifests with OneWare, then install NodeJS and STruCpp through Extension Manager. RetroPLC discovers both installed NativeTools automatically. [NodeJS package source](https://raw.githubusercontent.com/pcbpat/OneWare.NodeJS/main/nodejs.json), [STruCpp package source](https://raw.githubusercontent.com/pcbpat/OneWare.STruCpp/main/strucpp.json)

For development, build the plugin in Rider or with .NET 10 and launch OneWare with the built module. Use `pixi run setup` when the firmware toolchain is needed. See the [repository README](https://github.com/pcbpat/RetroPLC_OneWareStudioExtension#readme) for Rider configuration and standalone West commands.
