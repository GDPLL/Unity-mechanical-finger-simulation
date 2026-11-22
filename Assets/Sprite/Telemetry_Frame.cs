// 遥测帧
public readonly struct Telemetry_Frame
{
    public readonly int Mode;
    public readonly int Current;
    public readonly int Target;
    public readonly float Rest1;
    public readonly float Rest2;

    public Telemetry_Frame(int mode, int current, int target, float rest1, float rest2)
    {
        Mode = mode;
        Current = current;
        Target = target;
        Rest1 = rest1;
        Rest2 = rest2;
    }
}
