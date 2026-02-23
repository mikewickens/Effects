using System;
using System.Runtime.InteropServices;
using UnityEngine;

[ExecuteAlways]
public class JugglerHD : MonoBehaviour
{
		private struct PerfectSphere
		{
			public Vector3 position;

			public float radius;

			public int material;
		}

		private const int FocusCellSize = 5;

		[Range(0f, 1f)]
		public float fade;

		public bool frameMotion = true;

		public int glassSpheres;

		public int cubeGlobes;

		public bool compareFade;

		public int reflectiveFloor;

		public bool enhance;

		[SerializeField]
		private Transform LightSourceTransform;

		[SerializeField]
		private Transform adjustPosition;

		[SerializeField]
		private Transform adjustPosition2;

		[SerializeField]
		private float adjust = 1f;

		[SerializeField]
		private float adjust2;

		[SerializeField]
		private float adjust3;

		[SerializeField]
		private float adjust4;

		[Header("Floor Shading")]
		[SerializeField]
		private float floorShininess = 160f;

		[SerializeField]
		private float floorSpecStrength = 1.6f;

		[SerializeField]
		private float floorReflStrength = 0.9f;

		[SerializeField]
		private float floorReflFadeDist = 12f;

		[SerializeField]
		private Color floorColor1 = new Color(1f, 0.95f, 0f, 1f);

		[SerializeField]
		private Color floorColor2 = new Color(0.15f, 0.8f, 0.1f, 1f);

		[Header("Demo Scroller")]
		[SerializeField]
		private DemoScroller demoScroller;

		[SerializeField]
		private Texture2DArray JugglerFrames;

		public float speed = 1f;

		[SerializeField]
		private float frameOffset;

		[SerializeField]
		private Transform cameraPosition;

		[NonSerialized]
		private Material lightfieldMaterial;

		private float cameraDistance;

		private float distanceToCamera;

		private float angleToCamera;

		public int ScreenWidth = 1920;

		public int ScreenHeight = 1080;

		public float Aspect = 1.7777778f;

		private static ComputeBuffer perfectSphereComputeBuffer;

		private static PerfectSphere[] perfectSphereList = new PerfectSphere[83];

		private Matrix4x4 projection;

		private Vector3 prevPosition;

		public float cameraSpeed;

		private int sphereIndex;

		private bool focusTargetFound;

		private float[,] sphereToCamDistances = new float[5, 5];

		private Matrix4x4 clip;

		private float focalPlaneDistance = 0.9f;

		private float fadeTime;

		private float smoothTime;

		private float time;

		public float ExternalTime => time;

		private Vector3 camPos;

		private Matrix4x4[] globeMatrices = new Matrix4x4[3];

		private Vector3[] globeRotations = new Vector3[3];

		private float prevTime;

		public Material LightfieldMaterial
		{
			get
			{
				if (lightfieldMaterial == null)
				{
					CreateLightfieldMaterial();
				}
				return lightfieldMaterial;
			}
		}

		private void CreateLightfieldMaterial()
		{
			lightfieldMaterial = new Material(Shader.Find("Holoplay/Lightfield"));
			lightfieldMaterial.SetBuffer("_SphereArray", perfectSphereComputeBuffer);
			lightfieldMaterial.SetTexture("_JugglerTex", JugglerFrames);
			lightfieldMaterial.SetFloat("_AspectRatio", 1.7777778f);
			lightfieldMaterial.SetInt("_2D", 1);
		}

		private void Awake()
		{
			prevPosition = base.transform.position;
			InitShaderSphereBuffer();
			Mathf.Atan2(0.375f, 0.9f);
			float num = Mathf.Atan2(0.5f, 0.9f) * 57.29578f;
			projection = Matrix4x4.Perspective(num * 2f, 0.75f, 0f, 10f);
			Vector4 column = projection.GetColumn(2);
			column = -column;
			projection.SetColumn(2, column);
			distanceToCamera = base.transform.position.magnitude;
		}

		private void OnEnable()
		{
			if (lightfieldMaterial == null)
			{
				CreateLightfieldMaterial();
			}
		}

		private void OnDisable()
		{
			if (lightfieldMaterial != null)
			{
				UnityEngine.Object.DestroyImmediate(lightfieldMaterial);
			}
		}

		private void OnDestroy()
		{
			if (perfectSphereComputeBuffer != null)
			{
				perfectSphereComputeBuffer.Release();
				perfectSphereComputeBuffer = null;
			}
		}

		private void InitShaderSphereBuffer()
		{
			if (perfectSphereComputeBuffer != null)
			{
				perfectSphereComputeBuffer.Release();
				perfectSphereComputeBuffer = null;
			}
			perfectSphereComputeBuffer = new ComputeBuffer(83, Marshal.SizeOf<PerfectSphere>());
		}

		private void ResetSphere2CamDistances()
		{
			for (int i = 0; i < 5; i++)
			{
				for (int j = 0; j < 5; j++)
				{
					sphereToCamDistances[j, i] = float.MaxValue;
				}
			}
		}

		private void UpdateDistanceToCamera()
		{
			int num = 0;
			float num2 = 0f;
			float num3 = float.MaxValue;
			for (int i = 0; i < 5; i++)
			{
				for (int j = 0; j < 5; j++)
				{
					float num4 = sphereToCamDistances[j, i];
					if (num4 < float.MaxValue)
					{
						if (num4 < num3)
						{
							num3 = num4;
						}
						num2 += num4;
						num++;
					}
				}
			}
			distanceToCamera = num2 / (float)num;
			float num5 = distanceToCamera - num3;
			float num6 = distanceToCamera / 0.9f;
			float num7 = 0.1f * num6;
			if (num5 > num7)
			{
				distanceToCamera -= num5 - num7;
			}
		}

		private void AddSphere(Vector3 pos, float radius, int material)
		{
			PerfectSphere perfectSphere = default(PerfectSphere);
			perfectSphere.position = pos;
			perfectSphere.radius = radius;
			perfectSphere.material = material;
			perfectSphereList[sphereIndex] = perfectSphere;
			sphereIndex++;
			float num = (camPos - pos).magnitude - radius;
			if (base.transform.InverseTransformPoint(pos).z - radius < 0f)
			{
				return;
			}
			Vector3 vector = clip.MultiplyPoint(pos);
			float num2 = Mathf.Abs(vector.x);
			float num3 = Mathf.Abs(vector.y);
			if (!(num2 > 1f) && !(num3 > 1f))
			{
				int num4 = (int)Mathf.Floor((vector.x * 0.5f + 0.5f) * 5f);
				int num5 = (int)Mathf.Floor((vector.y * 0.5f + 0.5f) * 5f);
				if (num < sphereToCamDistances[num4, num5])
				{
					sphereToCamDistances[num4, num5] = num;
					focusTargetFound = true;
				}
			}
		}

		private void OnRenderImage(RenderTexture source, RenderTexture destination)
		{
			Graphics.Blit(source, destination, lightfieldMaterial);
		}

		private void Update()
		{
			clip = projection * base.transform.worldToLocalMatrix;
			cameraSpeed = (base.transform.position - prevPosition).magnitude * 10f;
			prevPosition = base.transform.position;
			if (compareFade)
			{
				fadeTime += Time.deltaTime * 0.1f;
				if (fadeTime > 1f)
				{
					fadeTime -= Mathf.Floor(fadeTime);
				}
				fade = Mathf.Sin(fadeTime * (float)Math.PI * 2f) * 0.5f + 0.5f;
			}
			float t = Mathf.Lerp(5f * Time.deltaTime * speed, 1f, Mathf.Min(cameraSpeed, 1f));
			focalPlaneDistance = Mathf.Lerp(focalPlaneDistance, distanceToCamera, t);
			LightfieldMaterial.SetFloat("_Fade", fade);
			LightfieldMaterial.SetInt("_GlassSpheres", glassSpheres);
			LightfieldMaterial.SetInt("_CubeGlobes", cubeGlobes);
			LightfieldMaterial.SetInt("_ReflectiveFloor", reflectiveFloor);
			LightfieldMaterial.SetVector("_LightPosition", LightSourceTransform.position);
			LightfieldMaterial.SetFloat("_Adjust", adjust);
			LightfieldMaterial.SetFloat("_Adjust2", adjust2);
			LightfieldMaterial.SetFloat("_Adjust3", adjust3);
			LightfieldMaterial.SetFloat("_Adjust4", adjust4);
			LightfieldMaterial.SetFloat("_FocusDistance", focalPlaneDistance);
			LightfieldMaterial.SetFloat("_FloorShininess", floorShininess);
			LightfieldMaterial.SetFloat("_FloorSpecStrength", floorSpecStrength);
			LightfieldMaterial.SetFloat("_FloorReflStrength", floorReflStrength);
			LightfieldMaterial.SetFloat("_FloorReflFadeDist", floorReflFadeDist);
			LightfieldMaterial.SetColor("_FloorColor1", floorColor1);
			LightfieldMaterial.SetColor("_FloorColor2", floorColor2);
			if (demoScroller != null)
				demoScroller.ApplyToMaterial(LightfieldMaterial);
			lightfieldMaterial.SetMatrix("_CameraTransform", base.transform.localToWorldMatrix);
			lightfieldMaterial.SetMatrixArray("_GlobeRotations", globeMatrices);
			UpdateJuggler();
		}

		private void UpdateJuggler()
		{
			sphereIndex = 0;
			focusTargetFound = false;
			Transform transform = base.transform;
			camPos = transform.position;
			ResetSphere2CamDistances();
			float num = (-0.4755597f - camPos.y) / transform.forward.y;
			float num2 = distanceToCamera;
			distanceToCamera = float.MaxValue;
			angleToCamera = float.MaxValue;
			smoothTime += Time.deltaTime * 1.25f * speed;
			if (frameMotion)
			{
				time = Mathf.Floor(smoothTime * 24f + frameOffset) / 24f;
			}
			else
			{
				time = smoothTime;
			}
			LightfieldMaterial.SetFloat("_ExternalTime", time);
			float num3 = Mathf.Cos(time * (float)Math.PI * 2f) * 0.0112000005f + 0.0028f;
			Vector3 vector = new Vector3(Mathf.Lerp(-0.0113f, 0f, Mathf.Sin(time * (float)Math.PI * 2f) * 0.5f + 0.5f), num3 - 0.0888f, 0.0038f);
			float f = Mathf.Sin(time * (float)Math.PI * 2f) * 0.0333f + 0.0379f;
			Vector3 normalized = new Vector3(Mathf.Sin(f), Mathf.Cos(f), -0.0435f).normalized;
			Vector3 vector2 = new Vector3(normalized.y, 0f - normalized.x, 0f);
			Vector3 bodyVector = normalized * 0.155f;
			UpdateBody(vector, bodyVector);
			Vector3 vector3 = vector + normalized * 0.265f;
			AddSphere(vector3, 0.0225f, 1);
			Vector3 vector4 = vector3 + normalized * 0.073f;
			AddSphere(vector4, 0.06f, 2);

			Vector3 hairPos = vector4 + normalized * 0.005f + new Vector3(0f, 0f, -0.005f);
			AddSphere(hairPos, 0.06f, 5);
			Vector3 vector5 = vector4 + normalized * -0.001f + new Vector3(0f, 0f, 0.048f);
			Vector3 pos = vector5 + vector2 * -0.023f;
			AddSphere(pos, 0.018f, 3);
			Vector3 pos2 = vector5 + vector2 * 0.023f;
			AddSphere(pos2, 0.018f, 3);
			if (!enhance)
			{
				UpdateArmNew(elbowPos1: new Vector3(-0.1330711f, -0.06090057f, -0.03502348f), elbowPos2: new Vector3(-0.1638542f, -0.06170889f, -0.04937344f), handPos1: new Vector3(-0.205701f, -0.1631963f, 0.1747626f), handPos2: new Vector3(-0.1723142f, -0.1046455f, 0.162622f), bodyPos: vector, bodyDir: normalized, bodyTangent: vector2, leftRight: -1f, time: time);
			}
			else
			{
				UpdateArm(vector, normalized, vector2, -1f, time, 0.2f, 27.5764f, 0.1f, 0.348f, 0.15f);
			}
			if (!enhance)
			{
				UpdateArmNew(elbowPos1: new Vector3(0.2059535f, -0.06695729f, -0.06494752f), elbowPos2: new Vector3(0.2139776f, -0.06065086f, -0.04810308f), handPos1: new Vector3(0.267135f, -0.1515718f, 0.1650455f), handPos2: new Vector3(0.1993796f, -0.09376357f, 0.1693054f), bodyPos: vector, bodyDir: normalized, bodyTangent: vector2, leftRight: 1f, time: time);
			}
			else
			{
				UpdateArm(vector, normalized, vector2, 1f, time, -0.01f, 17.5764f, 0.12f, 0.1f, 0.149f);
			}
			if (!enhance)
			{
				UpdateLegNew(kneePos1: new Vector3(-0.0718934f, -0.2919172f, -4.939138E-07f), kneePos2: new Vector3(-0.06947324f, -0.2921065f, -0.02101809f), bodyPos: vector, bodyDir: normalized, tangentDir: vector2, leftRight: -1f, time: time, footPos: new Vector3(-0.085f, -0.4639091f, -0.035f));
			}
			else
			{
				UpdateLeg(vector, normalized, vector2, -1f, new Vector3(-0.085f, -0.4639091f, -0.035f), -(float)Math.PI / 6f);
			}
			if (!enhance)
			{
				UpdateLegNew(kneePos1: new Vector3(0.06099774f, -0.2860187f, 0.09104142f), kneePos2: new Vector3(0.07063742f, -0.2921929f, 0.05820643f), bodyPos: vector, bodyDir: normalized, tangentDir: vector2, leftRight: 1f, time: time, footPos: new Vector3(0.06f, -0.463551f, 0.056f));
			}
			else
			{
				UpdateLeg(vector, normalized, vector2, 1f, new Vector3(0.06f, -0.463551f, 0.056f), -0.17453292f);
			}
			UpdateGlobes(time);
			if (focusTargetFound)
			{
				UpdateDistanceToCamera();
			}
			else if (!focusTargetFound && num > 0f && num < 3f)
			{
				distanceToCamera = num;
				focusTargetFound = true;
			}
			float num4 = Mathf.Abs(distanceToCamera - num2);
			if (num4 > 1f)
			{
				distanceToCamera -= num4 - 1f;
			}
			if (distanceToCamera < 0.01f)
			{
				distanceToCamera = 0.01f;
			}
			if (!focusTargetFound)
			{
				distanceToCamera = num2;
			}
			if (perfectSphereComputeBuffer != null)
			{
				perfectSphereComputeBuffer.SetData(perfectSphereList);
			}
		}

		private void UpdateBody(Vector3 bodyPos, Vector3 bodyVector)
		{
			int sphereCount = 7;
			float startRadius = 0.07f;
			float endRadius = 0.097f;
			int material = 0;
			AddSphereArray(bodyPos, bodyVector, sphereCount, startRadius, endRadius, material);
		}

		private void AddSphereArray(Vector3 pos, Vector3 posDelta, int sphereCount, float startRadius, float endRadius, int material, int truncate = 0)
		{
			_ = 1f / (float)sphereCount;
			for (int i = 0; i < sphereCount - truncate; i++)
			{
				float num = (float)i / (float)(sphereCount - 1);
				Vector3 pos2 = pos + posDelta * num;
				AddSphere(pos2, Mathf.Lerp(startRadius, endRadius, num), material);
			}
		}

		private Vector3 AngleVector(float yaw, float pitch)
		{
			float num = Mathf.Cos(pitch);
			return new Vector3(Mathf.Cos(yaw) * num, Mathf.Sin(yaw) * num, Mathf.Sin(pitch));
		}

		private void UpdateArm(Vector3 bodyPos, Vector3 bodyDir, Vector3 bodyTangent, float leftRight, float time, float upperSwing, float upperAngle, float lowerSwing, float lowerAngle, float upperTwist)
		{
			float f = time * (float)Math.PI * 2f;
			Vector3 vector = bodyPos + 0.22f * bodyDir + 0.085f * leftRight * bodyTangent;
			float f2 = upperAngle * ((float)Math.PI / 180f);
			Vector3 vector2 = new Vector3(leftRight * Mathf.Cos(f2), Mathf.Sin(f2), 0f);

			float f3 = (0f - Mathf.Sin(f)) * upperSwing;
			Vector3 vector3 = new Vector3(0f, Mathf.Sin(f3), Mathf.Cos(f3));

			Vector3 vector4 = Vector3.Cross(vector2, vector3) * leftRight;

			Vector3 vector5 = vector4 * 0.223f;
			AddSphereArray(vector, vector5, 8, 0.022f, 0.022f, 1, 1);
			Vector3 vector6 = vector + vector5;
			f2 = (0f - Mathf.Sin(f)) * lowerSwing + lowerAngle;
			Vector3 vector7 = new Vector3(0f, Mathf.Cos(f2), Mathf.Sin(f2));

			f2 = Mathf.Sin(f) * upperTwist;
			vector3 = Vector3.Cross(new Vector3(Mathf.Cos(f2) * leftRight, 0f, Mathf.Sin(f2)), vector7) * leftRight;

			vector5 = vector3 * 0.1896668f;
			AddSphereArray(vector6, vector5, 11, 0.022f, 0.011f, 1);
		}

		private void UpdateArmNew(Vector3 bodyPos, Vector3 bodyDir, Vector3 bodyTangent, float leftRight, float time, Vector3 handPos1, Vector3 handPos2, Vector3 elbowPos1, Vector3 elbowPos2)
		{
			float f = time * (float)Math.PI * 2f;
			Vector3 vector = bodyPos + 0.216f * bodyDir + 0.084f * leftRight * bodyTangent;
			Vector3 vector2 = Vector3.Lerp(elbowPos1, elbowPos2, Mathf.Sin(f) * 0.5f + 0.5f);
			AddSphereArray(vector, vector2 - vector, 8, 0.023f, 0.023f, 1, 1);
			Vector3 vector3 = Vector3.Lerp(handPos1, handPos2, Mathf.Sin(f) * 0.5f + 0.5f);
			AddSphereArray(vector2, vector3 - vector2, 11, 0.022f, 0.012f, 1);
		}

		private void UpdateLeg(Vector3 bodyPos, Vector3 bodyDir, Vector3 tangentDir, float leftRight, Vector3 footPos, float legAimAngle)
		{
			Vector3 vector = bodyPos + -0.04284833f * bodyDir + 0.072f * leftRight * tangentDir;
			Vector3 vector2 = footPos - vector;
			Vector3 normalized = Vector3.Cross(Vector3.Cross(rhs: new Vector3(Mathf.Sin(legAimAngle), 0f, Mathf.Cos(legAimAngle)), lhs: vector2), vector2).normalized;
			float num = 0.173f;
			float num2 = 0.183f;
			float num3 = vector2.magnitude;
			if (num3 > num + num2)
			{
				num3 = num + num2;
			}
			float num4 = Mathf.Sin(Mathf.Acos((num * num + num3 * num3 - num2 * num2) / (2f * num * num3))) * num;
			float num5 = Mathf.Sqrt(num * num - num4 * num4);
			Vector3 vector3 = vector2 / num3;
			Vector3 vector4 = vector + vector3 * num5 + num4 * normalized;
			AddSphereArray(vector, vector4 - vector, 8, 0.022f, 0.022f, 1, 1);
			AddSphereArray(vector4, footPos - vector4, 9, 0.022f, 0.011f, 1);
		}

		private void UpdateLegNew(Vector3 bodyPos, Vector3 bodyDir, Vector3 tangentDir, float leftRight, float time, Vector3 footPos, Vector3 kneePos1, Vector3 kneePos2)
		{
			Vector3 vector = bodyPos + -0.04284833f * Vector3.up + 0.072f * leftRight * Vector3.right;
			float f = (time + 0f) * (float)Math.PI * 2f;
			Vector3 vector2 = Vector3.Lerp(kneePos1, kneePos2, Mathf.Cos(f) * 0.5f + 0.5f);
			AddSphereArray(vector, vector2 - vector, 8, 0.024f, 0.024f, 1, 1);
			AddSphereArray(vector2, footPos - vector2, 9, 0.024f, 0.011f, 1);
		}

		private Vector3 GlobePos(float time, float height)
		{
			float num = 0.18f;
			float num2 = -7.85f;
			float num3 = (0f - num2) * 0.5f * time + 0.5f * num2 * (time * time);
			return new Vector3(0.01144838f - num + time * num * 2f, -0.061f + num3 * height, 0.1596958f);
		}

		private void UpdateGlobes(float time)
		{
			float num = 0.49f;
			for (int i = 0; i < 3; i++)
			{
				float num2 = Mathf.Repeat(time + (float)i, 3f);
				float num3 = num;
				float num4 = 1f;
				if (num2 >= 2f)
				{
					num3 *= 0.25f;
					num2 = 3f - num2;
					num4 = -1f;
				}
				else
				{
					num2 *= 0.5f;
				}
				globeRotations[i] += num4 * (time - prevTime) * new Vector3(97f, 61f, 0f);
				globeMatrices[i] = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(globeRotations[i]), Vector3.one);
				Vector3 pos = GlobePos(num2, num3);
				AddSphere(pos, 0.072f, 4);
			}
			prevTime = time;
		}
	}
