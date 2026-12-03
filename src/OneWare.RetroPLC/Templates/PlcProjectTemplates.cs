namespace OneWare.RetroPLC.Templates;

internal static class PlcProjectTemplates
{
    public const string Starter = "Structured Text PLC Project";
    public const string MainSource = "POUs/Programs/Main.st";

    public static IReadOnlyList<string> Directories { get; } =
    [
        "DataTypes/Structures", "DataTypes/Enumerations", "DataTypes/Aliases and Subranges",
        "DataTypes/Arrays", "POUs/Programs", "POUs/Function Blocks", "POUs/Functions",
        "Interfaces", "Configurations", "Tests"
    ];

    public static IReadOnlyDictionary<string, string> Sources { get; } = new Dictionary<string, string>
    {
        [MainSource] = """
            PROGRAM Main
                VAR
                    counter : INT;
                END_VAR

                counter := counter + 1;
            END_PROGRAM
            """,
        ["Configurations/Configuration1.st"] = """
            CONFIGURATION Configuration1
                RESOURCE PLC_CPU ON PLC
                    TASK MainTask(INTERVAL := T#100ms, PRIORITY := 1);
                    PROGRAM MainInst WITH MainTask : Main;
                END_RESOURCE
            END_CONFIGURATION
            """
    };
}
