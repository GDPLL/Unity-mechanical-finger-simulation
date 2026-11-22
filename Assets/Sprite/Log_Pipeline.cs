using System;
using System.Text;

// Py 日志管线
public class Log_Pipeline : IPipeline_Input, IPipeline_Output<string>
{
    public event Action<string> Output;

    public void Input(byte[] payload)
    {
        string text = Encoding.UTF8.GetString(payload);

        if (text.StartsWith(Udp_Receive_Pipeline.TAG_LOG))
            text = text.Substring(Udp_Receive_Pipeline.TAG_LOG.Length);

        Output?.Invoke(text.Trim());
    }
}
