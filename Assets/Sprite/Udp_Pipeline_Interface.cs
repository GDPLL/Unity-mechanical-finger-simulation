using System;

// 管线输入接口
public interface IPipeline_Input
{
    void Input(byte[] payload);
}

// 管线泛型输出接口
public interface IPipeline_Output<T>
{
    event Action<T> Output;
}

