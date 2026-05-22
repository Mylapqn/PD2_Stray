using UnityEngine;

public class PushInteract : InteractableRecieverBehaviour
{
	public Transform TargetTransform;
	public Vector3 PushDirection;
	public float PushSpeed;

	private bool _isPushing;
	private Vector3 _originalPosition;
	private void Start()
	{
		_originalPosition = TargetTransform.position;
	}

	private void Update()
	{
		Vector3 target = _originalPosition;
		if (_isPushing)
		{
			target += PushDirection;
			if (TargetTransform.position == target) _isPushing = false;
		}
		TargetTransform.position = Vector3.MoveTowards(TargetTransform.position, target, PushSpeed * Time.deltaTime);
	}
	protected override void OnInteract()
	{
		base.OnInteract();
		_isPushing = true;
	}
}
