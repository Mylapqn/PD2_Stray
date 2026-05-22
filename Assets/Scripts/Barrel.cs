using UnityEngine;

public class Barrel : MonoBehaviour
{
	public bool IsCatInside = false;
	public Transform BarrelVisual;

	[SerializeField] private LayerMask _playerMask;
	[SerializeField] private LayerMask _collisionMask;
	[SerializeField] private float _barrelRadius = 2;
	[SerializeField] private AudioSource _audioSource;
	[SerializeField] private float _audioVolume = 0.2f;

	private CatMovementController _currentCatInside = null;


	void Update()
	{
		if (IsCatInside)
		{
			Vector3 catVelocity = _currentCatInside.Velocity;
			float movementVelocity = Vector3.Dot(catVelocity, transform.right);
			_audioSource.volume = Mathf.Clamp01(Mathf.Abs(movementVelocity)) * _audioVolume;
			Vector3 movementVector = movementVelocity * transform.right;
			Vector3 movementDirection = movementVector.normalized;
			Vector3 rayOrigin = BarrelVisual.transform.position + movementDirection * _barrelRadius;
			if (!Physics.Raycast(rayOrigin, movementDirection, 0.03f, _collisionMask))
			{
				transform.position += movementVector * Time.deltaTime;
				BarrelVisual.Rotate(0, 0, -movementVelocity / _barrelRadius * Time.deltaTime * Mathf.Rad2Deg);
			}
		}
		else
		{
			_audioSource.volume = 0;
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (!IsObjectInMask(other.gameObject, _playerMask))
		{
			return;
		}
		IsCatInside = true;
		_currentCatInside = other.GetComponent<CatMovementController>();
		_currentCatInside.IsInBarrel = true;
	}

	private void OnTriggerExit(Collider other)
	{
		if (!IsObjectInMask(other.gameObject, _playerMask))
		{
			return;
		}
		IsCatInside = false;
		_currentCatInside.IsInBarrel = false;
		_currentCatInside = null;
	}

	private void OnDrawGizmosSelected()
	{
		if (BarrelVisual != null)
			Gizmos.DrawWireSphere(BarrelVisual.transform.position, _barrelRadius);
	}

	private bool IsObjectInMask(GameObject go, LayerMask mask)
	{
		return (mask & (1 << go.layer)) != 0;
	}
}
