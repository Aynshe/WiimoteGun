using System;

namespace WiimoteGun
{
    internal enum HmBinaryMessageType : byte
    {
        Heartbeat = 0,
        MouseAbsolute = 1,
        MouseRelative = 2,
        Keyboard = 3,
        Gamepad = 4,
        GamepadXInput = 5
    }

    /// <summary>
    /// HM2 wire format: 8-byte header followed by a fixed-size little-endian
    /// payload. Header: 'H','M', version, type, player, reserved, UInt16 length.
    /// </summary>
    internal static class HmBinaryProtocol
    {
        internal const byte Version = 2;
        internal const int HeaderSize = 8;
        internal const int MaxPayloadSize = 32;
        internal const int MaxFrameSize = HeaderSize + MaxPayloadSize;
        internal const string Handshake = "HELLO:HM2";
        internal const string HandshakeResponse = "OK HM2";

        internal static byte[] CreateHeartbeat()
        {
            return CreateFrame(HmBinaryMessageType.Heartbeat, 0);
        }

        internal static byte[] CreateMouse(int playerIndex, int x, int y, int buttons, int wheel, bool relative)
        {
            byte[] frame = CreateFrame(relative ? HmBinaryMessageType.MouseRelative : HmBinaryMessageType.MouseAbsolute, playerIndex);
            SetInt32(frame, HeaderSize, x);
            SetInt32(frame, HeaderSize + 4, y);
            SetInt32(frame, HeaderSize + 8, buttons);
            SetInt32(frame, HeaderSize + 12, wheel);
            return frame;
        }

        internal static byte[] CreateKeyboard(int playerIndex, int modifiers, byte[] keyCodes)
        {
            byte[] frame = CreateFrame(HmBinaryMessageType.Keyboard, playerIndex);
            SetInt32(frame, HeaderSize, modifiers);
            for (int i = 0; i < 6; i++)
                frame[HeaderSize + 4 + i] = keyCodes != null && i < keyCodes.Length ? keyCodes[i] : (byte)0;
            return frame;
        }

        internal static byte[] CreateGamepad(int playerIndex, int throttle, int x, int y, int hat, int rx, int ry, int buttons)
        {
            byte[] frame = CreateFrame(HmBinaryMessageType.Gamepad, playerIndex);
            SetInt32(frame, HeaderSize, throttle);
            SetInt32(frame, HeaderSize + 4, x);
            SetInt32(frame, HeaderSize + 8, y);
            SetInt32(frame, HeaderSize + 12, hat);
            SetInt32(frame, HeaderSize + 16, rx);
            SetInt32(frame, HeaderSize + 20, ry);
            SetInt32(frame, HeaderSize + 24, buttons);
            return frame;
        }

        internal static byte[] CreateGamepadXInput(int playerIndex, int lx, int ly, int rx, int ry, int lt, int rt, int hat, int buttons)
        {
            byte[] frame = CreateFrame(HmBinaryMessageType.GamepadXInput, playerIndex);
            SetInt32(frame, HeaderSize, lx);
            SetInt32(frame, HeaderSize + 4, ly);
            SetInt32(frame, HeaderSize + 8, rx);
            SetInt32(frame, HeaderSize + 12, ry);
            SetInt32(frame, HeaderSize + 16, lt);
            SetInt32(frame, HeaderSize + 20, rt);
            SetInt32(frame, HeaderSize + 24, hat);
            SetInt32(frame, HeaderSize + 28, buttons);
            return frame;
        }

        internal static bool TryReadHeader(byte[] header, int count, out HmBinaryMessageType type, out int playerIndex, out int payloadLength)
        {
            type = HmBinaryMessageType.Heartbeat;
            playerIndex = 0;
            payloadLength = 0;
            if (header == null || count != HeaderSize || header.Length < HeaderSize ||
                header[0] != (byte)'H' || header[1] != (byte)'M' || header[2] != Version || header[5] != 0)
                return false;

            byte rawType = header[3];
            if (rawType > (byte)HmBinaryMessageType.GamepadXInput) return false;
            type = (HmBinaryMessageType)rawType;
            playerIndex = header[4];
            payloadLength = header[6] | (header[7] << 8);

            if (payloadLength != GetExpectedPayloadLength(type)) return false;
            return type == HmBinaryMessageType.Heartbeat
                ? playerIndex == 0
                : playerIndex >= 1 && playerIndex <= 4;
        }

        internal static int GetExpectedPayloadLength(HmBinaryMessageType type)
        {
            switch (type)
            {
                case HmBinaryMessageType.Heartbeat: return 0;
                case HmBinaryMessageType.MouseAbsolute:
                case HmBinaryMessageType.MouseRelative: return 16;
                case HmBinaryMessageType.Keyboard: return 12;
                case HmBinaryMessageType.Gamepad: return 28;
                case HmBinaryMessageType.GamepadXInput: return 32;
                default: return -1;
            }
        }

        internal static int GetInt32(byte[] buffer, int offset)
        {
            return buffer[offset] |
                   (buffer[offset + 1] << 8) |
                   (buffer[offset + 2] << 16) |
                   (buffer[offset + 3] << 24);
        }

        private static byte[] CreateFrame(HmBinaryMessageType type, int playerIndex)
        {
            int payloadLength = GetExpectedPayloadLength(type);
            var frame = new byte[HeaderSize + payloadLength];
            frame[0] = (byte)'H';
            frame[1] = (byte)'M';
            frame[2] = Version;
            frame[3] = (byte)type;
            frame[4] = (byte)playerIndex;
            frame[5] = 0;
            frame[6] = (byte)(payloadLength & 0xFF);
            frame[7] = (byte)(payloadLength >> 8);
            return frame;
        }

        private static void SetInt32(byte[] buffer, int offset, int value)
        {
            buffer[offset] = (byte)value;
            buffer[offset + 1] = (byte)(value >> 8);
            buffer[offset + 2] = (byte)(value >> 16);
            buffer[offset + 3] = (byte)(value >> 24);
        }
    }
}