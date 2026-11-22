using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

// 数据记录类，负责双通道 CSV 采集与保存
public class Data_Record_Manage
{
    private readonly string _recordFolder;
    private readonly int _targetRows;
    private readonly StringBuilder _csvBuf = new StringBuilder();
    private readonly object _gate = new object();

    private bool _recording;
    private int _recordCount;
    private volatile bool _completed;

    public bool IsRecording => _recording;

    public Data_Record_Manage(string recordFolder, int targetRows)
    {
        _recordFolder = recordFolder;
        _targetRows = targetRows;
    }

    // 开始记录
    public void Start()
    {
        lock (_gate)
        {
            _recording = true;
            _recordCount = 0;
            _completed = false;
            _csvBuf.Clear();
            _csvBuf.AppendLine("emg_col0,emg_col1");
        }

        ClearFolder();
        Debug.Log($"Data_Record_Manage|Start|目标 {_targetRows} 行");
    }

    // 停止记录
    public void Stop()
    {
        lock (_gate) _recording = false;
        Debug.Log($"Data_Record_Manage|Stop|当前 {_recordCount} 行");
    }

    // 记录一帧双通道数据
    public void Record(float r1, float r2)
    {
        lock (_gate)
        {
            if (!_recording) return;

            _csvBuf.Append(r1.ToString("R", CultureInfo.InvariantCulture))
                   .Append(',')
                   .Append(r2.ToString("R", CultureInfo.InvariantCulture))
                   .Append('\n');
            _recordCount++;

            if (_recordCount < _targetRows) return;

            _recording = false;
            Save();
            _completed = true;
        }
    }

    // 取出完成标记
    public bool ConsumeCompleted()
    {
        if (!_completed) return false;
        _completed = false;
        return true;
    }

    // 清空 CSV 目录
    private void ClearFolder()
    {
        string folder = GetFolderPath();
        if (!Directory.Exists(folder)) return;

        foreach (string f in Directory.GetFiles(folder, "*.csv"))
            File.Delete(f);

        Debug.Log($"Data_Record_Manage|ClearFolder|已清空 {folder}");
    }

    // 保存 CSV
    private void Save()
    {
        string folder = GetFolderPath();
        Directory.CreateDirectory(folder);

        string fileName = System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv";
        string path = Path.Combine(folder, fileName);
        File.WriteAllText(path, _csvBuf.ToString(), Encoding.UTF8);

        Debug.Log($"Data_Record_Manage|Save|已保存 {_recordCount} 行 -> {path}");
    }

    // 记录目录
    private string GetFolderPath()
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", _recordFolder));
    }
}
