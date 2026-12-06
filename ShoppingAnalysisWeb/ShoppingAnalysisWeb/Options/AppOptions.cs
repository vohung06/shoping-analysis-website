namespace ShoppingAnalysisWeb.Options
{
    public class StorageOptions
    {
        public string WorkspaceRoot { get; set; } = "App_Data/workspaces";
        public int TtlHours { get; set; } = 2;
        public int MaxUploadMB { get; set; } = 100;
    }

    public class PythonOptions
    {
        public string Executable { get; set; } = "python";
        public string Script { get; set; } = "PythonScripts/analyze.py";
        public int TimeoutSeconds { get; set; } = 180;
    }
}
