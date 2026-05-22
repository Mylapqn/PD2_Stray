using UnityEngine;

public class CameraRigController : MonoBehaviour
{
	// Settings
	[SerializeField] private PlayerInputHandler _playerInput;
	[SerializeField] private Transform _targetTransform;
	[SerializeField] private float _sensitivity = 0.3f;
	[SerializeField] private float _rotationSpeed = 4f;
	[SerializeField] private float _minPitch = -30f;
	[SerializeField] private float _maxPitch = 60f;
	[SerializeField] private float _maxCameraDistance = 2f;
	[SerializeField] private float _minCameraDistance = 0.5f;
	[SerializeField] private float _cameraHeight = 0.5f;
	[SerializeField] private float _minCameraHeight = 0.2f;
	[SerializeField] private float _cameraZoomInSpeed = 10f;
	[SerializeField] private float _cameraZoomOutSpeed = 3f;
	[SerializeField] private LayerMask _cameraBlockingMask;
	[SerializeField] private LayerMask _cameraBlockingInsideBarrel;

	// Public
	public Transform CameraOrbitCenter;
	public Camera TargetCamera;
	public CatMovementController CatMovement;

	// Private
	private float _pitch;
	private float _yaw;
	private float _targetPitch;
	private float _targetYaw;
	private float _cameraDistance;
	private float _targetCameraDistance;
	private float _cameraDistanceRatio;


	void Update()
	{
		HandleRotation();
		CameraOrbitCenter.localPosition = Vector3.up * Mathf.Lerp(_minCameraHeight, _cameraHeight, _cameraDistanceRatio);
		HandleCameraDistance();
	}

	private void LateUpdate()
	{
		HandlePosition();
	}

	void HandlePosition()
	{
		Vector3 targetPosition = _targetTransform.position;
		transform.position = targetPosition;
	}

	void HandleRotation()
	{
		Vector2 lookInput = _playerInput.LookInput * _sensitivity;
		_targetYaw += lookInput.x;
		_targetPitch -= lookInput.y;
		_targetPitch = Mathf.Clamp(_targetPitch, _minPitch, _maxPitch);
		_pitch = Mathf.Lerp(_pitch, _targetPitch, _rotationSpeed * Time.deltaTime);
		_yaw = Mathf.LerpAngle(_yaw, _targetYaw, _rotationSpeed * Time.deltaTime);
		CameraOrbitCenter.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
	}

	void HandleCameraDistance()
	{
		if (Physics.Raycast(CameraOrbitCenter.position, -CameraOrbitCenter.forward, out RaycastHit hitInfo, _maxCameraDistance, CatMovement.IsInBarrel ? _cameraBlockingInsideBarrel : _cameraBlockingMask))
		{
			float newDistance = hitInfo.distance - 0.2f;
			newDistance = Mathf.Clamp(newDistance, _minCameraDistance, _maxCameraDistance);
			_cameraDistanceRatio = newDistance / _maxCameraDistance;
			_targetCameraDistance = newDistance;
		}
		else
		{
			_targetCameraDistance = _maxCameraDistance;
			_cameraDistanceRatio = 1f;
		}
		if (_cameraDistance > _targetCameraDistance)
		{
			_cameraDistance = Mathf.Lerp(_cameraDistance, _targetCameraDistance, Time.deltaTime * _cameraZoomInSpeed);
		}
		else
		{
			_cameraDistance = Mathf.Lerp(_cameraDistance, _targetCameraDistance, Time.deltaTime * _cameraZoomOutSpeed);
		}
		TargetCamera.transform.localPosition = new Vector3(0f, 0f, -_cameraDistance);
	}
}
