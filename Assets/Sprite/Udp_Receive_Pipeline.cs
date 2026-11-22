using System.Collections.Generic;
using System.Text;
using UnityEngine;

// UDP 接收处理管线，负责拆帧与分类
public class Udp_Receive_Pipeline
{
    // 协议标签
    public const string TAG_TELEMETRY = "TEL";
    public const string TAG_BLUETOOTH = "BLE";
    public const string TAG_LOG = "LOG";

    // 帧符号
    public static readonly byte[] FRAME_START = { (byte)'<' };
    public static readonly byte[] FRAME_END = { (byte)'>' };
    public const int LEN_DIGITS = 4;
    public const int MAX_PAYLOAD = 65536;

    private readonly List<byte> _buffer;
    private readonly Telemetry_Pipeline _telemetry;
    private readonly Bluetooth_Pipeline _bluetooth;
    private readonly Log_Pipeline _log;

    public Udp_Receive_Pipeline(List<byte> buffer, Main_Date dataStore,
                                Telemetry_Pipeline telemetry,
                                Bluetooth_Pipeline bluetooth,
                                Log_Pipeline log)
    {
        _buffer = buffer;
        _telemetry = telemetry;
        _bluetooth = bluetooth;
        _log = log;

        if (_buffer == null)
        {
            Debug.LogError("Udp_Receive_Pipeline|ctor|缓冲区未指定");
            return;
        }

        if (dataStore == null)
        {
            Debug.LogError("Udp_Receive_Pipeline|ctor|Main_Date 未指定");
            return;
        }

        if (_telemetry == null || _bluetooth == null || _log == null)
        {
            Debug.LogError("Udp_Receive_Pipeline|ctor|管线未指定");
            return;
        }

        _telemetry.Output += dataStore.PushTelemetry;
        _bluetooth.Output += dataStore.PushBluetooth;
        _log.Output += dataStore.PushLog;
    }

    // 传入一包原始数据
    public void Push(byte[] data)
    {
        if (data == null || data.Length == 0) return;

        _buffer.AddRange(data);
        Parse();
    }

    // 拆帧循环
    private void Parse()
    {
        while (_buffer.Count > 0)
        {
            int start = FindStart();

            if (start < 0)
            {
                _buffer.Clear();
                return;
            }

            if (start > 0)
                _buffer.RemoveRange(0, start);

            int headerLen = FRAME_START.Length + LEN_DIGITS;
            if (_buffer.Count < headerLen)
                return;

            if (!TryParseLength(headerLen, out int payloadLen) || payloadLen > MAX_PAYLOAD)
            {
                _buffer.RemoveAt(0);
                continue;
            }

            int total = headerLen + payloadLen + FRAME_END.Length;
            if (_buffer.Count < total)
                return;

            if (!EndMatches(headerLen + payloadLen))
            {
                _buffer.RemoveAt(0);
                continue;
            }

            byte[] payload = new byte[payloadLen];
            _buffer.CopyTo(headerLen, payload, 0, payloadLen);
            _buffer.RemoveRange(0, total);

            Dispatch(payload);
        }
    }

    // 查找开始符
    private int FindStart()
    {
        int last = _buffer.Count - FRAME_START.Length;

        for (int i = 0; i <= last; i++)
        {
            bool match = true;

            for (int j = 0; j < FRAME_START.Length; j++)
            {
                if (_buffer[i + j] == FRAME_START[j]) continue;
                match = false;
                break;
            }

            if (match) return i;
        }

        return -1;
    }

    // 解析长度符
    private bool TryParseLength(int offset, out int length)
    {
        length = 0;

        for (int i = 0; i < LEN_DIGITS; i++)
        {
            byte b = _buffer[offset + i];
            if (b < '0' || b > '9') return false;

            length = length * 10 + (b - '0');
        }

        return true;
    }

    // 校验结束符
    private bool EndMatches(int offset)
    {
        if (offset + FRAME_END.Length > _buffer.Count) return false;

        for (int i = 0; i < FRAME_END.Length; i++)
            if (_buffer[offset + i] != FRAME_END[i]) return false;

        return true;
    }

    // 按前三字符分类
    private void Dispatch(byte[] payload)
    {
        string text = Encoding.UTF8.GetString(payload);

        if (text.StartsWith(TAG_BLUETOOTH))
        {
            _bluetooth.Input(payload);
            return;
        }

        if (text.StartsWith(TAG_TELEMETRY) || Telemetry_Pipeline.IsTelemetry(text))
        {
            _telemetry.Input(payload);
            return;
        }

        _log.Input(payload);
    }
}
