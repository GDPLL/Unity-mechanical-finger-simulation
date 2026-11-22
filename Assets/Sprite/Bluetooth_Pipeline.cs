using System;
using System.Text;

// 蓝牙数据管线
public class Bluetooth_Pipeline : IPipeline_Input, IPipeline_Output<string>
{
    public event Action<string> Output;

    public void Input(byte[] payload)
    {
        string text = Encoding.UTF8.GetString(payload);

        if (text.StartsWith(Udp_Receive_Pipeline.TAG_BLUETOOTH))
            text = text.Substring(Udp_Receive_Pipeline.TAG_BLUETOOTH.Length);

        Output?.Invoke(text.Trim());
    }
}
