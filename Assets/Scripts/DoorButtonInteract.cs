using UnityEngine;

public class DoorButtonInteract : InteractableRecieverBehaviour
{
	public Transform DoorHinge;
	public float Speed = 40f;
	public bool IsOpen = false;

	private float _doorRotation;
	private float _targetRotation;

	void Update()
	{
		_targetRotation = IsOpen ? 90 : 0;
		if (_doorRotation != _targetRotation)
		{
			_doorRotation = Mathf.MoveTowards(_doorRotation, _targetRotation, Time.deltaTime * Speed);
			DoorHinge.rotation = Quaternion.Euler(0, _doorRotation, 0);
		}
	}

	protected override void OnInteract()
	{
		base.OnInteract();
		IsOpen = !IsOpen;
	}
}
