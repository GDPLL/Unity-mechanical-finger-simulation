using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

// 遥测数据管线
public class Telemetry_Pipeline : IPipeline_Input, IPipeline_Output<Telemetry_Frame>
{
    private static readonly Regex Pattern = new Regex(
        @"^M(\d+)C(\d+)T(\d+)A([-\d.]+)B([-\d.]+)$", RegexOptions.Compiled);

    public event Action<Telemetry_Frame> Output;

    // 是否符合遥测格式
    public static bool IsTelemetry(string text)
    {
        return !string.IsNullOrEmpty(text) && Pattern.IsMatch(text.Trim());
    }

    public void Input(byte[] payload)
    {
        string text = Encoding.UTF8.GetString(payload).Trim();

        if (text.StartsWith(Udp_Receive_Pipeline.TAG_TELEMETRY))
            text = text.Substring(Udp_Receive_Pipeline.TAG_TELEMETRY.Length).Trim();

        Match m = Pattern.Match(text);
        if (!m.Success)
        {
            Debug.LogError($"Telemetry_Pipeline|Input|格式不匹配: {text}");
            return;
        }

        Telemetry_Frame frame = new Telemetry_Frame(
            int.Parse(m.Groups[1].Value),
            int.Parse(m.Groups[2].Value),
            int.Parse(m.Groups[3].Value),
            float.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture),
            float.Parse(m.Groups[5].Value, CultureInfo.InvariantCulture));

        Output?.Invoke(frame);
    }
}
