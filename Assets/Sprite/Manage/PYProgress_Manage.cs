using System;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

// Py 进程管理，负责中转进程与训练进程的启动和结束
public class PYProgress_Manage : MonoBehaviour
{
    private Process _pythonProcess;     // Py 中转进程
    private Process _trainProcess;      // 训练进程
    private bool _subscribed;           // 事件订阅状态

    // 订阅训练请求事件
    public void Subscribe()
    {
        if (_subscribed) return;

        AppEvents events = AppEvents.Instance;
        if (events == null)
        {
            Debug.LogError("PYProgress_Manage|Subscribe|AppEvents 未找到");
            return;
        }

        events.TrainRequested += StartTrain;
        _subscribed = true;
    }

    // 退订训练请求事件
    public void Unsubscribe()
    {
        if (!_subscribed) return;

        AppEvents events = AppEvents.Instance;
        if (events != null) events.TrainRequested -= StartTrain;
        _subscribed = false;
    }

    // 启动 Py 中转进程
    public void StartPy()
    {
        if (_pythonProcess != null && !_pythonProcess.HasExited) return;

        string scriptPath = StaticPath_Manage.ResolveInputPath(StaticPath_Manage.PythonScriptPath);
        if (scriptPath == null)
        {
            Debug.LogError("PYProgress_Manage|StartPy|脚本未找到");
            return;
        }

        string pyExe = StaticPath_Manage.GetPythonExe();
        if (string.IsNullOrEmpty(pyExe))
        {
            Debug.LogError("PYProgress_Manage|StartPy|解释器未找到");
            return;
        }

        try
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = pyExe,
                Arguments = $"\"{scriptPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";

            _pythonProcess = new Process { StartInfo = psi, EnableRaisingEvents = true };
            _pythonProcess.OutputDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data)) Debug.Log($"[Python] {e.Data}");
            };
            _pythonProcess.ErrorDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data)) Debug.LogError($"[Python] {e.Data}");
            };

            _pythonProcess.Start();
            _pythonProcess.BeginOutputReadLine();
            _pythonProcess.BeginErrorReadLine();

            Debug.Log($"PYProgress_Manage|StartPy|已启动 PID: {_pythonProcess.Id}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"PYProgress_Manage|StartPy|启动失败: {ex.Message}");
        }
    }

    // 结束 Py 中转进程
    public void StopPy()
    {
        if (_pythonProcess == null || _pythonProcess.HasExited) return;

        try
        {
            _pythonProcess.Kill();
            _pythonProcess.WaitForExit(2000);
            Debug.Log("PYProgress_Manage|StopPy|已结束");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"PYProgress_Manage|StopPy|结束失败: {ex.Message}");
        }

        _pythonProcess.Dispose();
        _pythonProcess = null;
    }

    // 启动训练进程
    public void StartTrain()
    {
        string scriptPath = StaticPath_Manage.ResolveInputPath(StaticPath_Manage.TrainScriptPath);
        if (scriptPath == null)
        {
            Debug.LogError("PYProgress_Manage|StartTrain|脚本未找到");
            return;
        }

        string outDir = StaticPath_Manage.ResolveOutputPath(StaticPath_Manage.TrainOutputDir);
        string dataDir = StaticPath_Manage.ResolveOutputPath(StaticPath_Manage.TrainDataDir);

        string pyExe = StaticPath_Manage.GetPythonExe();
        if (string.IsNullOrEmpty(pyExe))
        {
            Debug.LogError("PYProgress_Manage|StartTrain|解释器未找到");
            return;
        }

        StopTrain();

        try
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = pyExe,
                Arguments = $"\"{scriptPath}\" --data-dir \"{dataDir}\" --output-dir \"{outDir}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";

            _trainProcess = new Process { StartInfo = psi, EnableRaisingEvents = true };
            _trainProcess.OutputDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data)) Debug.Log($"[Train] {e.Data}");
            };
            _trainProcess.ErrorDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data)) Debug.LogError($"[Train] {e.Data}");
            };
            _trainProcess.Exited += (s, e) =>
            {
                if (_trainProcess == null || !_trainProcess.HasExited) return;

                if (_trainProcess.ExitCode == 0)
                {
                    Debug.Log("PYProgress_Manage|StartTrain|训练完成");
                    AppEvents.Instance?.PublishTrainingStatus(TrainingStatus.Completed);
                }
                else
                {
                    Debug.LogError($"PYProgress_Manage|StartTrain|训练失败 退出码 {_trainProcess.ExitCode}");
                    AppEvents.Instance?.PublishTrainingStatus(TrainingStatus.Failed);
                }

                _trainProcess.Dispose();
                _trainProcess = null;
            };

            _trainProcess.Start();
            _trainProcess.BeginOutputReadLine();
            _trainProcess.BeginErrorReadLine();

            Debug.Log($"PYProgress_Manage|StartTrain|已启动 PID: {_trainProcess.Id}");
            AppEvents.Instance?.PublishTrainingStatus(TrainingStatus.Running);
        }
        catch (Exception ex)
        {
            Debug.LogError($"PYProgress_Manage|StartTrain|启动失败: {ex.Message}");
        }
    }

    // 结束训练进程
    public void StopTrain()
    {
        if (_trainProcess == null || _trainProcess.HasExited) return;

        try
        {
            _trainProcess.Kill();
            _trainProcess.WaitForExit(3000);
            Debug.Log("PYProgress_Manage|StopTrain|已结束");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"PYProgress_Manage|StopTrain|结束失败: {ex.Message}");
        }

        _trainProcess.Dispose();
        _trainProcess = null;
    }
}
