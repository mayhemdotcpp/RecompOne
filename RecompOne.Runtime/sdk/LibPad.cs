using RecompOne.Runtime.Context;
using RecompOne.Runtime.Hardware;
using RecompOne.Runtime.Host;
using RecompOne.Runtime.Memory;

namespace RecompOne.Runtime.Sdk;

public static class LibPad
{
    private const byte Connected = 0x00;
    private const byte Disconnected = 0xFF;
    private const byte DigitalId = 0x41;
    private const uint PadStateDiscon = 0;
    private const uint PadStateStable = 6;

    private static uint _buf1;
    private static uint _buf2;

    private const byte SmallMotor = 0;

    private sealed class Actuators
    {
        public uint Buffer;
        public int Length;
        public readonly byte[] Align = [0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF];
    }

    private static readonly Actuators[] _actuators = [new(), new()];

    internal static void Reset()
    {
        _buf1 = 0;
        _buf2 = 0;
        ResetActuators();
    }

    internal static void Detach()
    {
        _buf1 = 0;
        _buf2 = 0;
        ResetActuators();
    }

    public static void PadInitDirect(CpuContext c, IMemory m)
    {
        _buf1 = c.A0;
        _buf2 = c.A1;
        Log.Sdk($"PadInitDirect buf1=0x{_buf1:X8} buf2=0x{_buf2:X8}");
        c.V0 = 0;
    }

    public static void PadStartCom(CpuContext c, IMemory m)
    {
        Refresh(m);
        c.V0 = 0;
    }

    public static void PadStopCom(CpuContext c, IMemory m)
    {
        c.V0 = 0;
    }

    public static void PadEnableCom(CpuContext c, IMemory m)
    {
        c.V0 = 0;
    }

    public static void PadChkVsync(CpuContext c, IMemory m)
    {
        c.V0 = 1;
    }

    public static void PadChkMtap(CpuContext c, IMemory m)
    {
        c.V0 = 0;
    }

    public static void PadGetState(CpuContext c, IMemory m)
    {
        c.V0 = IsPort1(c.A0) || Controller.Connected2 ? PadStateStable : PadStateDiscon;
    }

    public static void PadInfoMode(CpuContext c, IMemory m)
    {
        c.V0 = 0;
    }

    public static void PadInfoComb(CpuContext c, IMemory m)
    {
        c.V0 = 0;
    }

    public static void PadInfoAct(CpuContext c, IMemory m)
    {
        c.V0 = (int)c.A2 < 0 ? 2u : 1u;
    }

    public static void PadSetMainMode(CpuContext c, IMemory m)
    {
        c.V0 = 0;
    }

    public static void PadSetActAlign(CpuContext c, IMemory m)
    {
        var ptr = c.A1;
        if (ptr == 0)
        {
            c.V0 = 0;
            return;
        }

        var act = _actuators[PortIndex(c.A0)];
        for (var i = 0; i < act.Align.Length; i++)
            act.Align[i] = m.ReadU8(ptr + (uint)i);

        c.V0 = 1;
    }

    //only registers the buffer, the values in it are sent to the pad on every vblank
    public static void PadSetAct(CpuContext c, IMemory m)
    {
        var act = _actuators[PortIndex(c.A0)];
        act.Buffer = c.A1;
        act.Length = (int)Math.Min(c.A2, (uint)act.Align.Length);
        c.V0 = 1;
    }

    internal static void PumpActuators(IMemory m)
    {
        for (var port = 0; port < _actuators.Length; port++)
        {
            var act = _actuators[port];
            byte small = 0, large = 0;
            if (act.Buffer != 0)
                for (var i = 0; i < act.Align.Length; i++)
                {
                    //0 is the small on/off motor, 1 the large variable one, 0xFF is unused
                    var motor = act.Align[i];
                    if (motor > 1 || i >= act.Length) continue;
                    var value = m.ReadU8(act.Buffer + (uint)i);
                    if (motor == SmallMotor) small = (byte)(value & 1);
                    else large = value;
                }

            InputManager.SetRumble(port, large, small);
        }
    }

    private static void ResetActuators()
    {
        for (var port = 0; port < _actuators.Length; port++)
        {
            _actuators[port] = new Actuators();
            InputManager.SetRumble(port, 0, 0);
        }
    }

    private static int PortIndex(uint port)
    {
        return IsPort1(port) ? 0 : 1;
    }

    public static void Refresh(IMemory m)
    {
        if (_buf1 != 0)
            WritePad(m, _buf1, Controller.State, true,
                Controller.RightX, Controller.RightY, Controller.LeftX, Controller.LeftY);
        if (_buf2 != 0)
            WritePad(m, _buf2, Controller.State2, Controller.Connected2,
                Controller.RightX2, Controller.RightY2, Controller.LeftX2, Controller.LeftY2);
    }

    private static bool IsPort1(uint port)
    {
        return (port & 0x10u) == 0;
    }

    private static void WritePad(IMemory m, uint buf, ushort buttons, bool present, byte rx, byte ry, byte lx, byte ly)
    {
        m.WriteU8(buf + 0, present ? Connected : Disconnected);
        m.WriteU8(buf + 1, present ? DigitalId : Disconnected);
        m.WriteU8(buf + 2, (byte)(buttons & 0xFF));
        m.WriteU8(buf + 3, (byte)(buttons >> 8));
        m.WriteU8(buf + 4, present ? rx : (byte)0x80);
        m.WriteU8(buf + 5, present ? ry : (byte)0x80);
        m.WriteU8(buf + 6, present ? lx : (byte)0x80);
        m.WriteU8(buf + 7, present ? ly : (byte)0x80);
    }
}