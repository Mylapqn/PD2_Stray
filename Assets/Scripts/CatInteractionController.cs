using System.Linq;
using UnityEngine;
using UnityEngine.Audio;

public class CatInteractionController : MonoBehaviour
{
	public InteractPrompt InteractPrompt;
	public float InteractRange = 1f;

	private PlayerInputHandler _input;
	private CatMovementController _catMovement;

	[Header("Audio")]
	[SerializeField] private AudioPool _audioPool;
	[SerializeField] private AudioResource _interactSound;

	void Awake()
	{
		_input = GetComponent<PlayerInputHandler>();
		_catMovement = GetComponent<CatMovementController>();
	}

	void Update()
	{
		bool showPrompt = false;
		string interactName = "Interact";
		if (!_catMovement.IsJumping)
		{
			Collider[] selectedColliders =
				Physics.OverlapSphere(
					position: transform.position,
					radius: InteractRange,
					layerMask: LayerMask.GetMask("Interactable"),
					queryTriggerInteraction: QueryTriggerInteraction.Collide)
				.OrderBy(c => Vector3.SqrMagnitude(c.transform.position - transform.position))
				.ToArray();

			// Find best collider to show prompt for
			foreach (Collider collider in selectedColliders)
			{
				if (collider != null && collider.TryGetComponent(out Interactable selectedInteractable))
				{
					if (selectedInteractable.AutoTrigger)
					{
						continue;
					}
					Vector2 screenPos = Camera.main.WorldToScreenPoint(selectedInteractable.transform.position);
					InteractPrompt.transform.position = screenPos;
					showPrompt = true;
					interactName = selectedInteractable.InteractionName;
					if (_input.Interact.WasPressedThisFrame)
					{
						selectedInteractable.Interact();
						//_audioPool.Play(_interactSound,0.3f);
					}
				}
			}
		}
		InteractPrompt.gameObject.SetActive(showPrompt);
		if (showPrompt)
		{
			InteractPrompt.PromptText.text = interactName;
		}

	}

	void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.yellow;
		Gizmos.DrawWireSphere(transform.position, InteractRange);
	}
}
