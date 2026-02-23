using SpaceNavigatorDriver;
using UnityEngine;

public class FlyAround : MonoBehaviour
{
	public bool HorizonLock = true;

	public bool RotationLock = true;

	public bool CameraSpace;

	public float moveSpeed = 1f;

	public float rotationSpeed = 1f;

	public float floorHeight = -0.4755597f;

	public Transform camTransform;

	public float moveDeadZone = 0.01f;

	public float rotateDeadZone = 0.01f;

	public void Update()
	{
		SpaceNavigatorHID current = SpaceNavigatorHID.current;
		if (current == null)
		{
			return;
		}
		Vector3 vector = current.Translation.ReadValue();
		if (vector.sqrMagnitude > moveDeadZone * moveDeadZone)
		{
			vector *= Time.deltaTime;
			if (CameraSpace)
			{
				base.transform.LookAt(camTransform);
				vector.Scale(new Vector3(-1f, 1f, -1f));
			}
			base.transform.Translate(vector * moveSpeed, Space.Self);
			Vector3 position = base.transform.position;
			if (position.y < floorHeight)
			{
				position.y = floorHeight;
			}
			base.transform.position = position;
		}
		if (RotationLock)
		{
			return;
		}
		Vector3 vector2 = SpaceNavigatorHID.current.Rotation.ReadValue();
		if (vector2.sqrMagnitude < rotateDeadZone * rotateDeadZone)
		{
			return;
		}
		vector2 *= Time.deltaTime;
		if (HorizonLock)
		{
			float num = vector2.x * rotationSpeed;
			float num2 = Mathf.Asin(0f - base.transform.forward.y) * 57.29578f + num;
			if (num2 > 89f)
			{
				num -= num2 - 89f;
			}
			if (num2 < -89f)
			{
				num -= num2 + 89f;
			}
			base.transform.Rotate(Vector3.up, vector2.y * rotationSpeed, Space.World);
			base.transform.Rotate(Vector3.right, num, Space.Self);
		}
		else
		{
			base.transform.Rotate(vector2 * rotationSpeed, Space.Self);
		}
	}
}
