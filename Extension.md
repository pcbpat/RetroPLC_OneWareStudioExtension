# RetroPLC

RetroPLC adds native IEC 61131-3 PLC project management to OneWare Studio. Create and open `.plcproj` projects from the File menu or Welcome screen. New projects include a Structured Text starter and task configuration under `ProjectFiles`. Project Settings saves Arduino Opta M7 target metadata and serial or UDP connection details.

OneWare.StructuredText owns editor support and LSP integration. OneWare.STruCpp supplies the native language server and compiler, and OneWare.NodeJS supplies the runtime. Symbol rename is currently disabled in OneWare.StructuredText because of the upstream declaration-range issue.

Register the shared package manifests, then install OneWare.StructuredText and its dependencies through Extension Manager. [NodeJS](https://raw.githubusercontent.com/pcbpat/OneWare.NodeJS/main/oneware-extension.json), [STruCpp](https://raw.githubusercontent.com/pcbpat/OneWare.STruCpp/main/oneware-extension.json), [StructuredText](https://raw.githubusercontent.com/pcbpat/OneWare.StructuredText/main/oneware-extension.json)

The standalone firmware backend uses West and Zephyr to build the RetroPLC Runtime. Use `pixi run setup` when you need that toolchain. IDE firmware actions, device connections, and online monitoring are planned. The repository README covers local Rider builds and standalone West commands. [Repository README](https://github.com/pcbpat/RetroPLC_OneWareStudioExtension#readme)
