using System;
using System.Runtime.InteropServices;

public static class MediaKeys
{
	public enum ButtonType
	{
		None = 0,
		Previous = 1,
		Next = 2,
		Pause = 3
	}

	private static readonly int VK_MEDIA_NEXT_TRACK = 176;

	private static readonly int VK_MEDIA_PREV_TRACK = 177;

	private static readonly int VK_MEDIA_PLAY_PAUSE = 179;

	[DllImport("User32.dll")]
	public static extern short GetAsyncKeyState(int vKey);

	public static ButtonType GetPressedButton()
	{
		ButtonType result = ButtonType.None;
		if (BitConverter.GetBytes(GetAsyncKeyState(VK_MEDIA_NEXT_TRACK))[0] == 1)
		{
			return ButtonType.Next;
		}
		if (BitConverter.GetBytes(GetAsyncKeyState(VK_MEDIA_PREV_TRACK))[0] == 1)
		{
			return ButtonType.Previous;
		}
		if (BitConverter.GetBytes(GetAsyncKeyState(VK_MEDIA_PLAY_PAUSE))[0] == 1)
		{
			return ButtonType.Pause;
		}
		return result;
	}
}
