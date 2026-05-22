using UnityEngine;

public class SoundInteract : InteractableRecieverBehaviour
{
	public AudioSource AudioSource;

	protected override void OnInteract()
	{
		base.OnInteract();
		AudioSource.Play();
	}
}
