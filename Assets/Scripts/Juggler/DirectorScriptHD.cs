using UnityEngine;
using UnityEngine.InputSystem;

public class DirectorScriptHD : MonoBehaviour
{
	private enum KeyFunctions
	{
		Quit = 10,
		Pause = 11,
		Compare = 12,
		FloorMaterial = 13,
		GlobeMaterial = 14,
		LightPosition = 15,
		SmoothMotion = 16,
		Enhance = 17,
		Volume = 18
	}

	[SerializeField]
	private JugglerHD jugglerHD;

	[SerializeField]
	private Transform camTransform;

	[SerializeField]
	private Transform lightTransform;

	[SerializeField]
	private FlyAround cameraFlyScript;

	[SerializeField]
	private FlyAround lightFlyScript;

	[SerializeField]
	private CameraController cameraControllerScript;

	[SerializeField]
	private CameraController lightControllerScript;

	[SerializeField]
	private AudioSource jugglerAudio;

	private bool smoothToggle;

	private int glassSpheres;

	private bool compareToggle;

	private int reflectiveFloor;

	private bool lightPositionToggle;

	private Vector3 origCamPosition;

	private Quaternion origCamOrientation;

	private Vector3 origLightPosition;

	private float speed;

	private float pauseSpeed;

	private Key[] keys = new Key[20]
	{
		Key.Digit1,
		Key.Digit2,
		Key.Digit3,
		Key.Digit4,
		Key.Digit5,
		Key.Digit6,
		Key.Digit7,
		Key.Digit8,
		Key.Digit9,
		Key.Digit0,
		Key.Escape,
		Key.Space,
		Key.C,
		Key.F,
		Key.G,
		Key.L,
		Key.M,
		Key.N,
		Key.V,
		Key.F1
	};

	private float audioTimer;

	private bool paused;

	private bool enhanced;

	private void Start()
	{
		origCamPosition = camTransform.position;
		origCamOrientation = camTransform.rotation;
		origLightPosition = lightTransform.position;
		Cursor.visible = false;
		Cursor.lockState = CursorLockMode.Confined;
		speed = jugglerHD.speed;
	}

	private void ResetCamera()
	{
		camTransform.SetPositionAndRotation(origCamPosition, origCamOrientation);
	}

	private void ResetLight()
	{
		lightTransform.position = origLightPosition;
	}

	private void Update()
	{
		audioTimer += Time.deltaTime * 30f / 24f * speed;
		if (audioTimer >= 1f)
		{
			audioTimer -= 1f;
			jugglerAudio.Play();
		}
		Keyboard kb = Keyboard.current;
		if (kb == null) return;
		switch (MediaKeys.GetPressedButton())
		{
		case MediaKeys.ButtonType.Next:
			ChangeGlobeMaterial();
			break;
		case MediaKeys.ButtonType.Previous:
			TogglePause();
			break;
		case MediaKeys.ButtonType.Pause:
			ToggleMute();
			break;
		}
		for (int i = 0; i < keys.Length; i++)
		{
			if (!kb[keys[i]].wasPressedThisFrame)
			{
				continue;
			}
			if (i < 10)
			{
				paused = false;
				SetSpeed((float)(i + 1) / 10f);
				continue;
			}
			switch ((KeyFunctions)i)
			{
			case KeyFunctions.Quit:
				Application.Quit();
				break;
			case KeyFunctions.Pause:
				TogglePause();
				break;
			case KeyFunctions.Enhance:
				ToggleEnhance();
				break;
			case KeyFunctions.FloorMaterial:
				reflectiveFloor = 1 - reflectiveFloor;
				jugglerHD.reflectiveFloor = reflectiveFloor;
				break;
			case KeyFunctions.GlobeMaterial:
				ChangeGlobeMaterial();
				break;
			case KeyFunctions.LightPosition:
				lightPositionToggle = !lightPositionToggle;
				EnableCamPosScripts(!lightPositionToggle);
				EnableLightPosScripts(lightPositionToggle);
				break;
			case KeyFunctions.SmoothMotion:
				ToggleSmoothMotion();
				break;
			case KeyFunctions.Compare:
				ToggleCompare();
				break;
			case KeyFunctions.Volume:
				ToggleMute();
				break;
			}
		}
	}

	private void ToggleSmoothMotion()
	{
		smoothToggle = !smoothToggle;
		jugglerHD.frameMotion = smoothToggle;
	}

	private void EnableCamPosScripts(bool enable)
	{
		cameraFlyScript.enabled = enable;
		cameraControllerScript.enabled = enable;
	}

	private void EnableLightPosScripts(bool enable)
	{
		lightFlyScript.enabled = enable;
		lightControllerScript.enabled = enable;
	}

	private void ToggleCompare()
	{
		compareToggle = !compareToggle;
		jugglerHD.compareFade = compareToggle;
		if (compareToggle)
		{
			ResetCamera();
			ResetLight();
			jugglerHD.frameMotion = true;
			jugglerHD.reflectiveFloor = 0;
			jugglerHD.glassSpheres = 0;
			smoothToggle = true;
			reflectiveFloor = 0;
			glassSpheres = 0;
		}
		else
		{
			jugglerHD.fade = 0f;
		}
	}

	private void ChangeGlobeMaterial()
	{
		glassSpheres = (glassSpheres + 1) % 3;
		jugglerHD.glassSpheres = glassSpheres;
	}

	private void ToggleMute()
	{
		bool mute = jugglerAudio.mute;
		jugglerAudio.mute = !mute;
	}

	private void SetSpeed(float newSpeed)
	{
		speed = newSpeed;
		jugglerHD.speed = newSpeed;
		jugglerAudio.pitch = speed;
	}

	private void TogglePause()
	{
		paused = !paused;
		if (paused)
		{
			pauseSpeed = speed;
			SetSpeed(0f);
		}
		else
		{
			SetSpeed(pauseSpeed);
		}
	}

	private void ToggleEnhance()
	{
		enhanced = !enhanced;
		jugglerHD.enhance = enhanced;
	}
}
