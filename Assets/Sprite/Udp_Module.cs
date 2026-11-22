using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Threading;

// UDP 方向
public enum Udp_Direction
{
    Receive,
    Send
}

// 发送申请
public class Udp_Send_Request
{
    public int ChunkSize;       // 传输分片大小
    public byte[] Data;         // 传输数据
    public int TargetPort;      // 目标端口

    public Udp_Send_Request(int chunkSize, byte[] data, int targetPort)
    {
        ChunkSize = chunkSize;
        Data = data;
        TargetPort = targetPort;
    }
}

// UDP 传输模块，只负责收发本身
public class Udp_Module
{
    private readonly Udp_Direction _direction;
    private readonly int _localPort;
    private readonly string _targetIp;
    private readonly ConcurrentQueue<Udp_Send_Request> _sendQueue = new ConcurrentQueue<Udp_Send_Request>();

    private Socket _socket;
    private volatile bool _running;

    public Udp_Module(Udp_Direction direction, int localPort, string targetIp = "127.0.0.1")
    {
        _direction = direction;
        _localPort = localPort;
        _targetIp = targetIp;
    }

    // Socket 服务启动时拉起
    public void Start()
    {
        _socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);

        if (_direction == Udp_Direction.Receive)
        {
            _socket.ReceiveBufferSize = 1024 * 1024;
            _socket.Bind(new IPEndPoint(IPAddress.Any, _localPort));
        }

        _running = true;
    }

    public void Stop()
    {
        _running = false;

        try { _socket?.Close(); }
        catch { }

        _socket = null;
    }

    // 接收循环，直接返回数据
    public byte[] ReceiveLoop()
    {
        if (!_running || _socket == null) return null;

        EndPoint remote = new IPEndPoint(IPAddress.Any, 0);
        byte[] buffer = new byte[65536];

        try
        {
            int len = _socket.ReceiveFrom(buffer, ref remote);
            if (len <= 0) return null;

            byte[] data = new byte[len];
            Array.Copy(buffer, data, len);
            return data;
        }
        catch (SocketException) { return null; }
        catch (ObjectDisposedException) { return null; }
    }

    // 发送循环，依次处理队列申请
    public void SendLoop()
    {
        while (_running)
        {
            if (!_sendQueue.TryDequeue(out Udp_Send_Request request))
            {
                Thread.Sleep(1);
                continue;
            }

            SendRequest(request);
        }
    }

    // 提交发送申请
    public void Enqueue(Udp_Send_Request request)
    {
        if (request == null || request.Data == null || request.Data.Length == 0)
        {
            UnityEngine.Debug.LogError("Udp_Module|Enqueue|申请为空");
            return;
        }

        _sendQueue.Enqueue(request);
    }

    // 按分片发送
    private void SendRequest(Udp_Send_Request request)
    {
        if (_socket == null)
        {
            UnityEngine.Debug.LogError("Udp_Module|SendRequest|Socket 未启动");
            return;
        }

        try
        {
            EndPoint target = new IPEndPoint(IPAddress.Parse(_targetIp), request.TargetPort);
            int chunk = Math.Max(1, request.ChunkSize);

            for (int i = 0; i < request.Data.Length; i += chunk)
            {
                int len = Math.Min(chunk, request.Data.Length - i);
                byte[] piece = new byte[len];
                Array.Copy(request.Data, i, piece, 0, len);
                _socket.SendTo(piece, target);
            }
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogError($"Udp_Module|SendRequest|发送失败: {e.Message}");
        }
    }
}
