using System.Diagnostics;
using System.IO;
using UnityEngine;

// 静态路径管理，集中解释器、脚本与目录定义
public static class StaticPath_Manage
{
    // Py 解释器路径，留空则从 PATH 查找
    public static string PythonExePath = @"C:\Users\ZhuanZ1\AppData\Local\Programs\Python\Python312\python.exe";

    public const string PythonScriptPath = "Assets/PY_UDP/Main.py";              // Py 中转脚本
    public const string TrainScriptPath = "Assets/ninapro_DB2/run_pipeline.py";  // 训练管线脚本
    public const string TrainOutputDir = "Assets/ninapro_DB2/ModelExport";       // 训练输出目录
    public const string TrainDataDir = "Assets/ninapro_DB2/data";                // 训练数据目录
    public const string ModelFileName = "lda_model.bin";                         // 回传模型文件名
    public const string RecordFolder = TrainDataDir;                             // CSV 记录目录

    // 提供 Py 解释器路径
    public static string GetPythonExe()
    {
        string pyExe = PythonExePath;

        bool looksLikePath = !string.IsNullOrEmpty(pyExe)
                             && (pyExe.IndexOf('/') >= 0 || pyExe.IndexOf('\\') >= 0);
        if (looksLikePath && !File.Exists(pyExe))
        {
            UnityEngine.Debug.LogWarning($"StaticPath_Manage|GetPythonExe|配置路径不存在，回退 PATH: {pyExe}");
            pyExe = null;
        }

        if (string.IsNullOrEmpty(pyExe))
            pyExe = FindPython();

        return string.IsNullOrEmpty(pyExe) ? null : pyExe;
    }

    // 查找已存在的输入文件或目录
    public static string ResolveInputPath(string relativePath)
    {
        string[] candidates = BuildPathCandidates(relativePath);

        foreach (string candidate in candidates)
        {
            if (File.Exists(candidate) || Directory.Exists(candidate))
                return candidate;
        }

        UnityEngine.Debug.LogError($"StaticPath_Manage|ResolveInputPath|未找到 {relativePath}");
        return null;
    }

    // 输出目录，不要求已存在
    public static string ResolveOutputPath(string relativePath)
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", relativePath));
    }

    // 模型文件完整路径
    public static string GetModelPath()
    {
        return ResolveInputPath(Path.Combine(TrainOutputDir, ModelFileName));
    }

    // 项目根与 StreamingAssets 两个候选
    private static string[] BuildPathCandidates(string relativePath)
    {
        return new[]
        {
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", relativePath)),
            Path.GetFullPath(Path.Combine(Application.streamingAssetsPath, TrimAssetsPrefix(relativePath))),
        };
    }

    // 去掉 Assets 前缀
    private static string TrimAssetsPrefix(string relativePath)
    {
        const string prefix = "Assets";
        if (relativePath.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase)
            && relativePath.Length > prefix.Length
            && (relativePath[prefix.Length] == '/' || relativePath[prefix.Length] == '\\'))
        {
            return relativePath.Substring(prefix.Length + 1);
        }
        return relativePath;
    }

    // PATH 中查找 py
    private static string FindPython()
    {
        string[] candidates = { "py", "python3", "python" };
        foreach (var name in candidates)
        {
            try
            {
                using (Process p = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = name,
                        Arguments = "--version",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                    }
                })
                {
                    p.Start();
                    p.WaitForExit(1000);
                    if (p.ExitCode == 0)
                        return name;
                }
            }
            catch { }
        }
        return null;
    }
}
