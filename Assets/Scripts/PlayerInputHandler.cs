using UnityEngine;
using UnityEngine.InputSystem;


public class PlayerInputHandler : MonoBehaviour, Controls.IPlayerActions
{
	public ButtonState Jump;
	public ButtonState Interact;
	public Vector2 MoveInput;
	public Vector2 LookInput;

	private Controls _controls;

	void Awake()
	{
		_controls = new Controls();
		_controls.Player.SetCallbacks(this);
	}

	void OnEnable() => _controls.Player.Enable();
	void OnDisable() => _controls.Player.Disable();

	void LateUpdate()
	{
		Jump.Flush();
		Interact.Flush();
	}
	public void OnInteract(InputAction.CallbackContext context)
	{
		Interact.Update(context);
	}

	public void OnJump(InputAction.CallbackContext context)
	{
		Jump.Update(context);
	}

	public void OnLook(InputAction.CallbackContext context)
	{
		if (context.phase == InputActionPhase.Performed)
		{
			LookInput = context.ReadValue<Vector2>();
		}
		else if (context.phase == InputActionPhase.Canceled)
		{
			LookInput = Vector2.zero;
		}
	}

	public void OnMove(InputAction.CallbackContext context)
	{
		if (context.phase == InputActionPhase.Performed)
		{
			MoveInput = context.ReadValue<Vector2>();
		}
		else if (context.phase == InputActionPhase.Canceled)
		{
			MoveInput = Vector2.zero;
		}
	}

	public struct ButtonState
	{
		public bool WasPressedThisFrame;
		public bool IsHeld;
		public bool WasReleasedThisFrame;

		public void Update(InputAction.CallbackContext ctx)
		{
			switch (ctx.phase)
			{
				case InputActionPhase.Started:
					WasPressedThisFrame = true;
					IsHeld = true;
					break;
				case InputActionPhase.Canceled:
					WasReleasedThisFrame = true;
					IsHeld = false;
					break;
			}
		}

		public void Flush()
		{
			WasPressedThisFrame = false;
			WasReleasedThisFrame = false;
		}
	}
}
