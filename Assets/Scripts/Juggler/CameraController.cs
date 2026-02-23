using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
	public float keyboardMoveSpeed = 1f;

	public float keyboardMoveAcceleration = 0.01f;

	public float controllerMoveSpeed = 1f;

	public float controllerLookSpeed = 1f;

	public float mouseLookSpeed = 1f;

	[SerializeField]
	private bool enableMouseLook = true;

	public float floorHeight = -0.4755597f;

	private Vector3 currentCameraSpeed = Vector3.zero;

	private Vector3 currentWorldCameraSpeed = Vector3.zero;

	private bool initialized;

	private int prevDir;

	public float currentVerticalRotation;

	private void Update()
	{
		UpdateInput();
	}

	private void UpdateInput()
	{
		Keyboard current = Keyboard.current;
		float num = 0f;
		if (current != null)
		{
			bool flag = current.leftArrowKey.isPressed || current.aKey.isPressed;
			bool flag2 = current.rightArrowKey.isPressed || current.dKey.isPressed;
			bool flag3 = current.upArrowKey.isPressed || current.wKey.isPressed;
			bool flag4 = current.downArrowKey.isPressed || current.sKey.isPressed;
			bool flag5 = current.pageUpKey.isPressed || current.qKey.isPressed;
			bool flag6 = current.pageDownKey.isPressed || current.eKey.isPressed;
			bool flag7 = false;
			bool[] array = new bool[3];
			float num2 = keyboardMoveAcceleration * Time.deltaTime;
			if (flag)
			{
				if (prevDir == 2)
				{
					currentCameraSpeed.x = 0f;
				}
				if (currentCameraSpeed.x > 0f - keyboardMoveSpeed)
				{
					currentCameraSpeed.x -= num2;
				}
				array[0] = true;
				flag7 = true;
				prevDir = 1;
			}
			if (flag2)
			{
				if (prevDir == 1)
				{
					currentCameraSpeed.x = 0f;
				}
				if (currentCameraSpeed.x < keyboardMoveSpeed)
				{
					currentCameraSpeed.x += num2;
				}
				array[0] = true;
				flag7 = true;
				prevDir = 2;
			}
			if (flag5)
			{
				if (prevDir == 4)
				{
					currentWorldCameraSpeed.y = 0f;
				}
				if (currentWorldCameraSpeed.y < keyboardMoveSpeed)
				{
					currentWorldCameraSpeed.y += num2;
				}
				array[1] = true;
				flag7 = true;
				prevDir = 3;
			}
			if (flag6)
			{
				if (prevDir == 3)
				{
					currentWorldCameraSpeed.y = 0f;
				}
				if (currentWorldCameraSpeed.y > 0f - keyboardMoveSpeed)
				{
					currentWorldCameraSpeed.y -= num2;
				}
				array[1] = true;
				flag7 = true;
				prevDir = 4;
			}
			if (flag3)
			{
				if (prevDir == 6)
				{
					currentCameraSpeed.z = 0f;
				}
				if (currentCameraSpeed.z < keyboardMoveSpeed)
				{
					currentCameraSpeed.z += num2;
				}
				array[2] = true;
				flag7 = true;
				prevDir = 5;
			}
			if (flag4)
			{
				if (prevDir == 5)
				{
					currentCameraSpeed.z = 0f;
				}
				if (currentCameraSpeed.z > 0f - keyboardMoveSpeed)
				{
					currentCameraSpeed.z -= num2;
				}
				array[2] = true;
				flag7 = true;
				prevDir = 6;
			}
			if (flag7)
			{
				base.transform.Translate(currentCameraSpeed * Time.deltaTime, Space.Self);
				base.transform.Translate(currentWorldCameraSpeed * Time.deltaTime, Space.World);
			}
			else
			{
				prevDir = 0;
			}
			if (!array[0])
			{
				currentCameraSpeed.x = 0f;
			}
			if (!array[1])
			{
				currentWorldCameraSpeed.y = 0f;
			}
			if (!array[2])
			{
				currentCameraSpeed.z = 0f;
			}
		}
		Gamepad current2 = Gamepad.current;
		if (current2 != null)
		{
			Vector2 vector = controllerMoveSpeed * Time.deltaTime * current2.leftStick.ReadValue();
			Vector2 vector2 = controllerLookSpeed * Time.deltaTime * current2.rightStick.ReadValue();
			float num3 = current2.leftTrigger.ReadValue();
			float num4 = current2.rightTrigger.ReadValue();
			if (vector.x != 0f || vector.y != 0f || num3 != 0f || num4 != 0f)
			{
				Vector3 translation = new Vector3(vector.x, 0f, vector.y);
				base.transform.Translate(translation, Space.Self);
				translation = controllerMoveSpeed * Time.deltaTime * new Vector3(0f, num3 - num4, 0f);
				base.transform.Translate(translation, Space.World);
			}
			if (vector2.x != 0f || vector2.y != 0f)
			{
				base.transform.Rotate(Vector3.up, vector2.x, Space.World);
				num = 0f - vector2.y;
			}
		}
		Mouse current3 = Mouse.current;
		if (enableMouseLook && current3 != null)
		{
			Vector2 vector3 = mouseLookSpeed * Time.deltaTime * current3.delta.ReadValue();
			if (initialized)
			{
				base.transform.Rotate(Vector3.up, vector3.x, Space.World);
				if (vector3.y != 0f)
				{
					num = 0f - vector3.y;
				}
			}
			else
			{
				initialized = true;
			}
		}
		Vector3 position = base.transform.position;
		if (position.y < floorHeight)
		{
			position.y = floorHeight;
		}
		base.transform.position = position;
		currentVerticalRotation = Mathf.Asin(0f - base.transform.forward.y) * 57.29578f;
		float num5 = currentVerticalRotation + num;
		if (num5 > 89f)
		{
			num -= num5 - 89f;
		}
		if (num5 < -89f)
		{
			num -= num5 + 89f;
		}
		base.transform.Rotate(Vector3.right, num, Space.Self);
	}
}
