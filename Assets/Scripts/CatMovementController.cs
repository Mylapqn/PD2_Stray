using System.Linq;
using UnityEngine;
using UnityEngine.Audio;
using static LineSegmentMath;

[RequireComponent(typeof(PlayerInputHandler))]
[RequireComponent(typeof(CharacterController))]
public class CatMovementController : MonoBehaviour
{
	// Settings
	[Header("Movement")]
	[SerializeField] private float _moveSpeed = 6f;
	[SerializeField] private float _acceleration = 12f;
	[SerializeField] private float _deceleration = 16f;

	[Header("Rotation")]
	[SerializeField] private float _rotationSpeed = 12f;

	[Header("Jump & Gravity")]
	[SerializeField] private float _gravity = -9.81f;
	[SerializeField] private float _groundedGravity = -2f; // small constant to keep grounded reliable
	[SerializeField] private Transform _jumpPrompt;
	[SerializeField] private float _minJumpHeight = 0.3f;
	[SerializeField] private float _maxJumpHeight = 1.5f;
	[SerializeField] private float _maxJumpDistance = 1.5f;
	[SerializeField] private float _maxJumpArcHeight = 0.5f;
	[SerializeField] private LayerMask _platformLayerMask;

	[Header("Camera")]
	[SerializeField] private Camera _mainCamera;

	[Header("Audio")]
	[SerializeField] private AudioPool _audioPool;
	[SerializeField] private float _stepInterval = 0.2f;
	[SerializeField] private AudioResource _stepSound;
	[SerializeField] private AudioResource _jumpStartSound;
	[SerializeField] private AudioResource _jumpLandSound;

	// Public
	public bool IsJumping => _isJumping;
	public bool IsInBarrel = false;
	public Vector3 Velocity => _velocity;

	// Private
	private PlayerInputHandler _input;
	private CharacterController _controller;
	private Transform _cameraTransform;

	private Vector3 _velocity;
	private Vector3 _facingDirection;
	private bool _isStandingAtEdge = false;
	private float _verticalSpeed;
	private bool _isJumpAvailable = false;
	private Vector3 _jumpTarget = Vector3.zero;
	private Vector3 _jumpStart = Vector3.zero;
	private bool _isJumping = false;
	private float _jumpTime = 0f;
	private float _maxJumpTime = 0f;
	private float _currentJumpArcHeight = 0f;
	private Vector3 _jumpPromptPosition;
	private Vector3 _raycastYOffset = Vector3.up * 0.1f; // to prevent raycast hitting ground
	private float _soundCooldown = 0f;
	private int _stepCount = 0;
	private Vector3? _forcePosition = null;




	void Awake()
	{
		_input = GetComponent<PlayerInputHandler>();
		_controller = GetComponent<CharacterController>();
		_cameraTransform = _mainCamera.transform;
	}

	private void Start()
	{
		UnityEngine.Cursor.lockState = CursorLockMode.Locked;
		UnityEngine.Cursor.visible = false;
	}
	void Update()
	{
		HandleGravity();
		HandleMovement();
		FindJumpTargets();
		HandleRotation();
		HandleJump();
		HandleStepSound();

		if (_isJumpAvailable)
		{
			SetScreenspaceJumpPromptPosition();
		}

		if (transform.position.y < -10)
		{
			// if fell out of world, spawn at scene center
			transform.position = new Vector3(0, 1, 0);
		}
		else if (_forcePosition.HasValue)
		{
			transform.position = _forcePosition.Value;
			_forcePosition = null;
		}
		else
		{
			// Single Move call per frame — combines XZ + Y
			Vector3 finalVelocity = _velocity;
			Vector3 finalMove = (finalVelocity + Vector3.up * _verticalSpeed) * Time.deltaTime;
			CollisionFlags collision = _controller.Move(finalMove);
		}
	}

	private void HandleStepSound()
	{
		if (!_isJumping && _controller.isGrounded)
		{
			if (_velocity.magnitude > 0.01f)
			{
				_soundCooldown -= Time.deltaTime * _velocity.magnitude / _moveSpeed;
				if (_soundCooldown <= 0f)
				{
					_stepCount++;
					_soundCooldown += _stepInterval;
					if (_stepCount == 2)
					{
						_stepCount = 0;
						_soundCooldown += _stepInterval * 0.5f;
					}
					PlaySound(_stepSound);
				}
			}
			else
			{
				_soundCooldown = 0f;
				_stepCount = 0;
			}
		}
	}

	// Movement

	void HandleMovement()
	{
		_isStandingAtEdge = false;
		if (!_isJumping)
		{
			Vector2 raw = _input.MoveInput;

			Vector3 camForward = Vector3.ProjectOnPlane(_cameraTransform.forward, Vector3.up).normalized;
			Vector3 camRight = Vector3.ProjectOnPlane(_cameraTransform.right, Vector3.up).normalized;

			Vector3 targetDirection = (camForward * raw.y + camRight * raw.x);

			Vector3 targetVelocity = targetDirection * _moveSpeed;
			if (IsInBarrel) targetVelocity *= 0.3f;



			float rate = targetVelocity.magnitude > 0.01f ? _acceleration : _deceleration;
			_velocity = Vector3.MoveTowards(_velocity, targetVelocity, rate * Time.deltaTime);
			if (targetVelocity.magnitude > 0.01f)
			{
				_facingDirection = Vector3.MoveTowards(_facingDirection, targetDirection, rate * Time.deltaTime);
			}
			_facingDirection.y = 0;

			Vector3 predictedPosition = transform.position + targetVelocity * 0.1f;

			CurrentPlatformEdgeGuardrails(predictedPosition);

		}
	}

	bool CurrentPlatformEdgeGuardrails(Vector3 predictedPosition)
	{
		// If there's no platform surface below and in front of the player, stop movement to prevent walking off edges
		if (!Physics.Raycast(predictedPosition + Vector3.up * 0.1f, Vector3.down, out RaycastHit hit, 0.2f, _platformLayerMask))
		{
			// get nearest line segment on the same height (current platform)
			LineRenderer[] edgesOnSameLevel = GameObject.FindGameObjectsWithTag("PlatformEdge")
				.Where(platform => platform.transform.position.y > transform.position.y - .1f && platform.transform.position.y < transform.position.y + .1f).Select(go => go.GetComponent<LineRenderer>())
				.ToArray();
			LinePoint closestPlatform = FindNearestPointOnPlatformEdges(edgesOnSameLevel, transform.position, requireLineOfSight: false, requireGap: false);
			if (closestPlatform.Distance < 0.2f)
			{
				Vector3 velDir = _velocity.normalized;
				float velMag = _velocity.magnitude;
				// remove velocity component towards edge to prevent walking off
				Vector3 thisToEdge = (closestPlatform.Point - transform.position);
				thisToEdge.y = 0f;
				thisToEdge.Normalize();
				Vector3 edgeToPlatformCenter = closestPlatform.Line.transform.position - closestPlatform.Point;
				edgeToPlatformCenter.Normalize();
				float dotSideOfEdge = Vector3.Dot(edgeToPlatformCenter, thisToEdge);
				if (dotSideOfEdge >= 0)
				{
					// Player is on wrong side of platform edge
					_forcePosition = closestPlatform.Point + thisToEdge * 0.01f;
					_velocity = thisToEdge;
					return true;
				}
				else
				{
					// Player is on correct side of platform edge but is approaching the edge
					float dot = Vector3.Dot(thisToEdge, velDir);
					if (dot > 0)
					{
						velDir -= thisToEdge * dot * 1.1f;
					}
					_velocity = velDir * velMag;
					_isStandingAtEdge = true;
					return true;
				}
			}
		}
		return false;
	}

	// Gravity

	void HandleGravity()
	{
		if (_controller.isGrounded)
		{
			// Small constant gravity keeps isGrounded reliable
			// Without this, isGrounded flickers on flat ground
			_verticalSpeed = _groundedGravity;
		}
		else
		{
			_verticalSpeed += _gravity * Time.deltaTime;
		}
	}

	private void HandleJump()
	{
		if (_input.Jump.IsHeld && _controller.isGrounded && !_isJumping)
		{
			if (_isJumpAvailable)
			{
				// Move jump target up to arc over edge
				_jumpTarget.y += 0.01f;
				// Move jump target away from player to ensure reaching platform
				Vector3 horizontalDiff = _jumpTarget - transform.position;
				horizontalDiff.y = 0f;
				horizontalDiff += horizontalDiff.normalized * 0.1f;
				_jumpTarget += horizontalDiff.normalized * 0.1f;
				_jumpStart = transform.position;
				float jumpDistance = Vector3.Distance(_jumpStart, _jumpTarget);
				float jumpDistanceRatio = jumpDistance / _maxJumpDistance;
				_currentJumpArcHeight = Mathf.Lerp(_maxJumpArcHeight, 0f, jumpDistanceRatio);
				_currentJumpArcHeight = 0;
				float verticalDiff = (_jumpTarget - _jumpStart).y;

				if (verticalDiff > 0)
				{
					// jump up to reach the target height plus arc height
					_verticalSpeed = Mathf.Sqrt((verticalDiff + _currentJumpArcHeight + 0.1f) * -2f * _gravity);
				}
				else
				{
					// jump up only to reach arc height, then fall down to target height
					_verticalSpeed = Mathf.Sqrt(_currentJumpArcHeight * -2f * _gravity);
				}
				// calculate time to reach the target horizontally
				float horizontalTime = horizontalDiff.magnitude / _moveSpeed / 2f;

				// calculate time to reach the target height using quadratic formula (formula: t = (-v0 - sqrt(v0^2 + 2 * g * h)) / g)
				float discriminant = _verticalSpeed * _verticalSpeed + 2f * _gravity * verticalDiff;

				if (discriminant < 0f)
				{
					_maxJumpTime = 0f;
					Debug.LogWarning("Unreachable jump height: " + verticalDiff);
					_verticalSpeed = 0f;
				}
				else
				{
					_maxJumpTime = (-_verticalSpeed - Mathf.Sqrt(discriminant)) / _gravity;
					if (_maxJumpTime < horizontalTime)
					{
						_maxJumpTime = horizontalTime;
						// recalculate vertical speed to ensure player doesn't fall before reaching the target horizontally (formula: v0 = (h - 0.5 * g * t^2) / t)
						_verticalSpeed = (verticalDiff - 0.5f * _gravity * _maxJumpTime * _maxJumpTime + 0.1f) / _maxJumpTime;
					}

					// start jump
					_velocity = horizontalDiff / _maxJumpTime;
					_controller.excludeLayers = ~0; // disable collisions
					_isJumping = true;
					_isJumpAvailable = false;
					_jumpPrompt.gameObject.SetActive(false);
					PlaySound(_jumpStartSound, .6f);
				}

			}
		}

		if (_isJumping)
		{
			_jumpTime += Time.deltaTime;
			float jumpProgress = _jumpTime / _maxJumpTime;
			Vector3 arcOffset = Vector3.up * Mathf.Sin(jumpProgress * Mathf.PI) * _currentJumpArcHeight;
			Vector3 currentTarget = Vector3.Lerp(_jumpStart, _jumpTarget, jumpProgress) + arcOffset;
			_facingDirection = (_velocity + _verticalSpeed * Vector3.up).normalized;
			if (jumpProgress >= 1)
			{
				// End jump
				_controller.excludeLayers = 0; // re-enable collisions
				_isJumping = false;
				_jumpTime = 0f;
				_velocity *= 0.1f;
				_verticalSpeed = 0f;
				_facingDirection.y = 0;
				PlaySound(_jumpLandSound, .3f);
			}
		}

		if (!_isJumping && !_controller.isGrounded)
		{
			// Player is falling. This only happens if the platform edge guardrails failed. Try snapping player back to nearest platform.
		}

		// Jump Height formula: v = sqrt(h * -2 * g)
		// verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
	}

	private void HandleRotation()
	{
		// Only rotate when actually moving
		if (_facingDirection.magnitude < 0.01f)
		{
			return;
		}
		Vector3 finalDirection = _facingDirection.normalized;

		Quaternion targetRotation = Quaternion.LookRotation(finalDirection);
		transform.rotation = Quaternion.Slerp(
			transform.rotation,
			targetRotation,
			_rotationSpeed * Time.deltaTime
		);
	}

	private void PlaySound(AudioResource sound, float volume = 1)
	{
		_audioPool.Play(sound, volume);
	}

	private void FindJumpTargets()
	{
		if (_isJumping)
		{
			return;
		}
		float maxDetectionDistance = 5f;
		Collider[] nearbyPlatforms = Physics.OverlapSphere(transform.position, maxDetectionDistance, _platformLayerMask);
		if (nearbyPlatforms.Length < 0)
		{
			return;
		}
		LineRenderer[] nearbyPlatformEdges = nearbyPlatforms.Select(x => x.GetComponent<Platform>().LineRenderer).ToArray();
		if (nearbyPlatformEdges.Length < 0)
		{
			return;
		}
		float bestDist = float.MaxValue;
		Vector3 bestPoint = Vector3.zero;

		// use predicted position to reward jumps towards the front
		Vector3 predictedPosition = transform.position + transform.forward * 0.25f;

		// If there's free space in front of the player, consider jumping down
		if (!Physics.Raycast(transform.position + _raycastYOffset, predictedPosition + _raycastYOffset, 0.4f, _platformLayerMask))
		{
			// If there's a platform surface below and in front of the player
			if (Physics.Raycast(predictedPosition + Vector3.up * 0.1f, Vector3.ProjectOnPlane(transform.forward, Vector3.up) * 0.3f + Vector3.down, out RaycastHit hit, 2f, _platformLayerMask))
			{
				// ignore very short drops, and only consider jumping down to flat surfaces
				if (hit.distance > 0.2f && hit.normal.y > 0.85f)
				{
					// penalize jumping down
					bestDist = hit.distance * 1.2f;
					bestPoint = hit.point;

				}
			}
		}
		// if player is not at platform edge, consider jumping up
		if (!_isStandingAtEdge)
		{
			// go through all platform edges above, available for jump
			LineRenderer[] platformEdgesAbove = nearbyPlatformEdges.Where(platform => platform.transform.position.y > transform.position.y + _minJumpHeight).ToArray();
			LinePoint closestPlatform = FindNearestPointOnPlatformEdges(platformEdgesAbove, predictedPosition, requireLineOfSight: true, requireGap: false);
			if (closestPlatform.Distance < bestDist)
			{
				bestDist = closestPlatform.Distance;
				bestPoint = closestPlatform.Point;
			}
		}
		// consider jumping across gaps on same level
		{
			// go through all platform edges at the same height, available for jump
			LineRenderer[] platformEdgesSameLevel = nearbyPlatformEdges.Where(platform => Mathf.Abs(platform.transform.position.y - transform.position.y) < _minJumpHeight).ToArray();
			LinePoint closestPlatform = FindNearestPointOnPlatformEdges(platformEdgesSameLevel, transform.position, requireLineOfSight: true, requireGap: true);
			if (closestPlatform.Distance < bestDist)
			{
				bestDist = closestPlatform.Distance;
				bestPoint = closestPlatform.Point;
			}
		}
		// set jump prompt based on best point
		if (bestDist < _maxJumpDistance)
		{
			SetJumpPromptAndTarget(bestPoint);
		}
		else
		{
			SetJumpPromptAndTarget();

		}

	}
	private void SetJumpPromptAndTarget()
	{
		// clear jump target
		_jumpPrompt.gameObject.SetActive(false);
		_isJumpAvailable = false;
	}
	private void SetJumpPromptAndTarget(Vector3 position)
	{
		_jumpTarget = position;
		_isJumpAvailable = true;
		_jumpPromptPosition = position;
		SetScreenspaceJumpPromptPosition();
		_jumpPrompt.gameObject.SetActive(true);
	}

	private void SetScreenspaceJumpPromptPosition()
	{
		_jumpPrompt.position = _mainCamera.WorldToScreenPoint(_jumpPromptPosition);
	}

	// finds nearest point on given platforms satisfying jump conditions
	private LinePoint FindNearestPointOnPlatformEdges(LineRenderer[] platformEdges, Vector3 comparisonPosition, bool requireLineOfSight, bool requireGap)
	{
		Vector3 bestPoint = Vector3.zero;
		LinePoint? bestLinePoint = new LinePoint(0, Vector3.zero, float.MaxValue, null);
		foreach (LineRenderer line in platformEdges)
		{
			if (line == null)
			{
				continue;
			}
			LinePoint closestSegmentPoint = line.GetNearestLineRendererSegment(comparisonPosition);

			// penalize points that aren't in front of the player
			float dot = Vector3.Dot((closestSegmentPoint.Point - transform.position).normalized, transform.forward);
			float dotPenalty = 1f - Mathf.Clamp01(dot * 0.5f + 0.5f);
			// strengthen penalty using power so that points behind the player are much less likely to be chosen
			dotPenalty = Mathf.Pow(dotPenalty, 2f) * 2f;
			closestSegmentPoint.Distance *= 1f + dotPenalty;

			// points directly behind are disabled
			if (dot <= -0.7f)
			{
				closestSegmentPoint.Distance = float.MaxValue;
			}

			if (!bestLinePoint.HasValue || bestLinePoint.HasValue && (closestSegmentPoint.Distance < bestLinePoint.Value.Distance))
			{
				if (requireLineOfSight)
				{
					// if there's a platform in the way, ignore this jump point
					if (Physics.Linecast(transform.position + _raycastYOffset, closestSegmentPoint.Point + _raycastYOffset, out RaycastHit hit, _platformLayerMask))
					{
						continue;
					}
				}
				if (requireGap)
				{
					// if there is no gap inbetween, ignore this jump point
					// bias the midpoint towards the target because gaps are more likely to be just before the edge of the platform
					Vector3 midPoint = Vector3.Lerp(transform.position, closestSegmentPoint.Point, 0.8f);
					if (Physics.Raycast(midPoint + Vector3.up * _maxJumpArcHeight, Vector3.down, out RaycastHit hit2, _maxJumpArcHeight + 0.4f, _platformLayerMask))
					{
						continue;
					}
				}
				bestLinePoint = closestSegmentPoint;
			}
		}
		return bestLinePoint.Value;
	}
}
